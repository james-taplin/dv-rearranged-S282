#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using DV.ModularAudioCar;
using UnityEngine;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 2 (27 Nov 2026): native chuff audio for six
    // beats per revolution. ChuffClipsSimReader.OnChuff indexes its low/medium/
    // high pressure banks with the engine's beat number ("number of entries must
    // match the number of chuffs per cycle"). The S282 banks hold four entries,
    // so beats 4 and 5 would throw inside the port's change event. Expanding a
    // short bank reuses its entries in order (i % length), the rule the Leader's
    // MultiCylinderChuffFix uses; a bank that is already long enough is kept, so
    // the two never expand twice.
    //
    // Loop pitch follows the native beat frequency, which already includes the
    // cylinder count. The stock loop pitch curves are straight lines through
    // zero that stop rising at their last key (16 or 32 Hz). At the same road
    // speed three cylinders beat 3/2 as fast, so without a change their loops
    // would stop rising at 2/3 of the stock road speed. Only those recognised
    // straight-line curves are lengthened by beats/stockBeats, which puts the
    // limit at the same road speed as stock; Unity still caps source pitch.
    // Custom curves, every volume curve (they follow the beat rate the ear
    // hears), the recordings and the ash loops are left as authored.
    //
    // Smoke needs no change: SteamSmokeParticlePortReader queues one puff per
    // event and never indexes by beat number.
    internal sealed class ThreeCylinderAudio
    {
        private readonly ChuffClipsSimReader reader;
        private readonly ChuffClipsSimReader.OrderedChuffClips[] low, medium, high;
        private ChuffClipsSimReader.OrderedChuffClips[] appliedLow, appliedMedium, appliedHigh;
        private readonly List<(LayeredAudio.Layer layer, AnimationCurve original, AnimationCurve applied)> curves =
            new List<(LayeredAudio.Layer, AnimationCurve, AnimationCurve)>();
        internal int ExtendedLoopCurves => curves.Count;

        private ThreeCylinderAudio(ChuffClipsSimReader reader)
        {
            this.reader = reader;
            low = reader.lowPressureClips; medium = reader.mediumPressureClips; high = reader.highPressureClips;
        }

        internal static ThreeCylinderAudio Apply(ChuffClipsSimReader reader, int beats, int stockBeats)
        {
            if (reader is null) throw new ArgumentNullException(nameof(reader));
            if (stockBeats <= 0 || beats < stockBeats) throw new ArgumentOutOfRangeException(nameof(beats));
            var state = new ThreeCylinderAudio(reader);
            try
            {
                reader.lowPressureClips = state.appliedLow = Expand(state.low, beats);
                reader.mediumPressureClips = state.appliedMedium = Expand(state.medium, beats);
                reader.highPressureClips = state.appliedHigh = Expand(state.high, beats);
                if (beats > stockBeats && (reader.chuffLoops?.Length > 0 || reader.waterChuffLoops?.Length > 0))
                    state.ExtendLoopCurves((float)beats / stockBeats);
                return state;
            }
            catch { state.Restore(); throw; }
        }

        // Separate from Apply: AnimationCurve is engine-native, so keeping it
        // here lets the bank expansion run (and be tested) without Unity.
        private void ExtendLoopCurves(float factor)
        {
            var seen = new HashSet<LayeredAudio.Layer>();
            foreach (var loops in new[] { reader.chuffLoops, reader.waterChuffLoops })
                foreach (var loop in loops ?? Array.Empty<ChuffClipsSimReader.ChuffLoop>())
                    foreach (var layer in loop?.chuffLoop?.layers ?? Array.Empty<LayeredAudio.Layer>())
                    {
                        if (layer == null || !layer.usePitchCurve || layer.pitchCurve == null || !seen.Add(layer)) continue;
                        if (!ThreeCylinderCurves.TryExtendLinear(layer.pitchCurve.keys, factor, out var keys)) continue;
                        var applied = new AnimationCurve(keys) { preWrapMode = layer.pitchCurve.preWrapMode, postWrapMode = layer.pitchCurve.postWrapMode };
                        curves.Add((layer, layer.pitchCurve, applied));
                        layer.pitchCurve = applied;
                    }
        }

        // Puts back only what this adapter still owns; anything another mod has
        // replaced since is left to that mod.
        internal void Restore()
        {
            if (appliedLow != null && ReferenceEquals(reader.lowPressureClips, appliedLow)) reader.lowPressureClips = low;
            if (appliedMedium != null && ReferenceEquals(reader.mediumPressureClips, appliedMedium)) reader.mediumPressureClips = medium;
            if (appliedHigh != null && ReferenceEquals(reader.highPressureClips, appliedHigh)) reader.highPressureClips = high;
            appliedLow = appliedMedium = appliedHigh = null;
            foreach (var (layer, original, applied) in curves)
                if (layer != null && ReferenceEquals(layer.pitchCurve, applied)) layer.pitchCurve = original;
            curves.Clear();
        }

        internal static T[] Expand<T>(T[] source, int beats) where T : class
        {
            if (source == null || source.Length == 0 || source.Length >= beats) return source;
            var result = new T[beats];
            for (int i = 0; i < beats; i++) result[i] = source[i % source.Length];
            return result;
        }
    }

    // Keyframe arithmetic only, so it can be checked with the real Unity struct
    // outside the game (AnimationCurve itself needs the engine).
    internal static class ThreeCylinderCurves
    {
        private static bool Near(float a, float b) => Math.Abs(a - b) <= .00005f * Math.Max(1f, Math.Abs(b));

        // A recognised stock pitch curve: two unweighted keys on one straight
        // line through zero, with both tangents equal to its slope. Its last key
        // moves out by `factor` along the same line; the first key is kept.
        internal static bool TryExtendLinear(Keyframe[] keys, float factor, out Keyframe[] result)
        {
            result = null;
            if (keys == null || keys.Length != 2 || !(factor > 1f) || float.IsInfinity(factor)) return false;
            var last = keys[1];
            if (!(last.time > 0f) || !(keys[0].time < last.time)) return false;
            float slope = last.value / last.time;
            if (!(slope > 0f)) return false;
            foreach (var key in keys)
                if (key.weightedMode != WeightedMode.None || !Near(key.value, key.time * slope) ||
                    !Near(key.inTangent, slope) || !Near(key.outTangent, slope)) return false;
            result = (Keyframe[])keys.Clone();
            last.time *= factor;
            last.value = last.time * slope;
            result[1] = last;
            return true;
        }
    }
}
#endif
