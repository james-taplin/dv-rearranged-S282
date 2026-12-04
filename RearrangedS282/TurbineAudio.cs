#if B99_TURBINE_TRIAL
using System;
using DV.ModularAudioCar;
using DV.Simulation.Controllers;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed class TurbineAudio : MonoBehaviour
    {
        private const int SampleRate = 24000;
        private const int LoopSamples = 2 * SampleRate;
        private static AudioClip aheadClip, reverseClip, exhaustClip;
        private AudioSource gearbox, stack;
        private TurbineDrive drive;
        private string chuffEventId;

        internal static TurbineAudio Create(TrainCar car, TurbineDrive drive, string eventId)
        {
            var config = ArticulatedEffects.TurbineChuffTemplate(car, eventId)?.regularChuffConfig;
            if (config == null)
                throw new InvalidOperationException("No native S282 chuff mixer configuration was found.");

            if (aheadClip == null) aheadClip = MakeLoop("Turbine ahead", 220f, 56);
            if (reverseClip == null) reverseClip = MakeLoop("Turbine astern", 360f, 57);
            if (exhaustClip == null) exhaustClip = MakeLoop("Turbine exhaust", 0f, 58);

            var root = new GameObject("[Rearranged S282] Turbine audio");
            try
            {
                root.transform.SetParent(car.transform, false);
                var audio = root.AddComponent<TurbineAudio>();
                audio.drive = drive;
                audio.chuffEventId = eventId;
                // Car-space datums from export_trial.py and the four-outlet hood.
                audio.gearbox = CreateSource(root.transform, "Gearbox", new Vector3(0f, 1.35f, 4.52605f), aheadClip, config);
                audio.stack = CreateSource(root.transform, "Stack", new Vector3(0f, 3.65f, 9.75f), exhaustClip, config);
                return audio;
            }
            catch
            {
                root.SetActive(false);
                Destroy(root);
                throw;
            }
        }

        private static AudioSource CreateSource(Transform root, string name, Vector3 position, AudioClip clip,
            ChuffClipsSimReader.IndividualChuffAudioSourceConfig config)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(root, false);
            source.transform.localPosition = position;
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
            source.volume = 0f;
            source.outputAudioMixerGroup = config.mixerGroup != null ? config.mixerGroup : NAudio.Default3DMixerGroup;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = config.minDistance;
            source.maxDistance = config.maxDistance;
            source.spread = config.spread;
            if (config.spatialCurve != null && config.spatialCurve.length > 0)
                source.SetCustomCurve(AudioSourceCurveType.SpatialBlend, config.spatialCurve);
            else source.spatialBlend = 1f;
            return source;
        }

        internal void StopNativeChuffs(AudioClipSimReadersController controller)
        {
            foreach (var entry in controller.entries)
            {
                if (!(entry is ChuffClipsSimReader reader) || reader.chuffEventPortId != chuffEventId) continue;
                reader.anyLoopOngoing = false;
                StopLoops(reader.chuffLoops);
                StopLoops(reader.waterChuffLoops);
                StopLoops(reader.ashChuffLoops);
            }
        }

        private static void StopLoops(ChuffClipsSimReader.ChuffLoop[] loops)
        {
            if (loops == null) return;
            foreach (var loop in loops)
                if (loop?.chuffLoop != null) loop.chuffLoop.Stop();
        }

        private void Update()
        {
            if (drive?.OwnsTorque != true || !DV.TimeUtil.IsFlowing)
            {
                StopSources();
                return;
            }

            bool reverse = drive.ReverseEngaged;
            var clip = reverse ? reverseClip : aheadClip;
            if (gearbox.clip != clip)
            {
                gearbox.Stop();
                gearbox.clip = clip;
                gearbox.volume = 0f;
            }
            float rotor = Mathf.Clamp01(drive.RotorRpm / (reverse ? 8300f : 9000f));
            float turning = Mathf.InverseLerp(15f, 400f, drive.RotorRpm);
            float flow = Mathf.Clamp01(drive.ExhaustKgPerSecond / 5.9f);
            Apply(gearbox, .52f + 1.18f * rotor, turning * (.14f + .28f * drive.Load));
            Apply(stack, .8f + .3f * flow, .64f * Mathf.Sqrt(flow));
        }

        private static void Apply(AudioSource source, float pitch, float volume)
        {
            float blend = 1f - Mathf.Exp(-Time.deltaTime / .07f);
            source.pitch = Mathf.Lerp(source.pitch, pitch, blend);
            source.volume = Mathf.Lerp(source.volume, volume, blend);
            if (source.volume > .001f)
            {
                if (!source.isPlaying) source.Play();
            }
            else if (source.isPlaying) source.Stop();
        }

        private void StopSources()
        {
            if (gearbox != null) { gearbox.Stop(); gearbox.volume = 0f; }
            if (stack != null) { stack.Stop(); stack.volume = 0f; }
        }

        private void OnDisable() => StopSources();

        internal void Release()
        {
            drive = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private static AudioClip MakeLoop(string name, float frequency, int seed)
        {
            // Crossfade the noise seam across the first 40 ms. Integer-Hz
            // harmonics and modulation already span whole cycles.
            const int overlap = SampleRate / 25;
            var random = new System.Random(seed);
            var noise = new float[LoopSamples + overlap];
            float low = 0f, mid = 0f;
            for (int i = 0; i < noise.Length; i++)
            {
                float white = 2f * (float)random.NextDouble() - 1f;
                low += .035f * (white - low);
                mid += .29f * (white - mid);
                noise[i] = .7f * mid + .3f * low;
            }

            var samples = new float[LoopSamples];
            for (int i = 0; i < samples.Length; i++)
            {
                float phase = i * (2f * Mathf.PI / SampleRate);
                float air = i < overlap ? Mathf.Lerp(noise[LoopSamples + i], noise[i], i / (float)overlap) : noise[i];
                float tone = frequency == 0f ? 0f :
                    .24f * Mathf.Sin(frequency * phase) +
                    .125f * Mathf.Sin(2f * frequency * phase) +
                    .045f * Mathf.Sin(5f * frequency * phase);
                samples[i] = tone + (frequency == 0f ? .82f : .16f) * air * (.9f + .1f * Mathf.Sin(3f * phase));
            }
            var clip = AudioClip.Create(name, LoopSamples, 1, SampleRate, false);
            if (clip != null && clip.SetData(samples, 0)) return clip;
            if (clip != null) Destroy(clip);
            throw new InvalidOperationException($"Could not create {name} audio.");
        }
    }
}
#endif
