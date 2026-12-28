using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oil.World
{
    /// <summary>
    /// All sound and music, generated in code. Every sound can be replaced later by adding a
    /// recording with the same name.
    /// </summary>
    public class StageSound : MonoBehaviour
    {
        private const int Rate = 22050;
        // Drones are all low notes, so they need little detail and are quick to generate.
        private const int DroneRate = 8000;

        /// <summary>Looping sounds; the others play once.</summary>
        private static readonly HashSet<string> Loops = new HashSet<string> { "wind", "engine", "fire", "train", "crickets", "room" };
        private static readonly Dictionary<string, float[]> Moods = new Dictionary<string, float[]>
        {
            // Frequencies held together. Close intervals make the unease.
            { "dread", new[] { 55f, 58.3f, 82.4f, 116.5f } },
            { "hollow", new[] { 65.4f, 98f, 103.8f } },
            { "tender", new[] { 98f, 146.8f, 196f, 246.9f } },
            { "work", new[] { 73.4f, 110f, 155.6f } },
            { "triumph", new[] { 73.4f, 110f, 146.8f, 220f, 233.1f } },
        };

        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource ambience, music, effects;

        /// <summary>Near-silence, for scenes played as the boy.</summary>
        public bool Deaf { get; set; }

        public static bool Known(string sound) => Loops.Contains(sound) || Once(sound) != null;
        public static bool KnownMood(string mood) => mood == "off" || Moods.ContainsKey(mood);

        private void Awake()
        {
            ambience = Source(true);
            music = Source(true);
            effects = Source(false);
        }

        private AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        private void Update()
        {
            float level = Deaf ? 0.02f : 1f;
            ambience.volume = Mathf.MoveTowards(ambience.volume, 0.35f * level, Time.unscaledDeltaTime * 2);
            music.volume = Mathf.MoveTowards(music.volume, 0.22f * level, Time.unscaledDeltaTime * 0.4f);
            effects.volume = 0.7f * level;
        }

        public void Play(string sound)
        {
            if (!Loops.Contains(sound))
            {
                effects.PlayOneShot(Clip(sound));
                return;
            }
            ambience.clip = Clip(sound);
            ambience.volume = 0;
            ambience.Play();
        }

        public void StopAmbience() => ambience.Stop();

        public void Music(string mood)
        {
            music.Stop();
            if (mood == "off") return;
            music.clip = Clip("music " + mood);
            music.volume = 0;
            music.Play();
        }

        private AudioClip Clip(string sound)
        {
            if (clips.TryGetValue(sound, out AudioClip clip)) return clip;
            float[] samples = sound.StartsWith("music ") ? Drone(Moods[sound.Substring(6)]) : Loops.Contains(sound) ? Loop(sound) : Once(sound);
            if (samples == null) throw new ArgumentException($"No sound '{sound}'.");
            clip = AudioClip.Create(sound, samples.Length, 1, sound.StartsWith("music ") ? DroneRate : Rate, false);
            clip.SetData(samples, 0);
            clips.Add(sound, clip);
            return clip;
        }

        // --- Synthesis ---

        private static float[] Make(float seconds, Func<float, float> wave, int rate = Rate)
        {
            var samples = new float[(int)(seconds * rate)];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave(i / (float)rate), -1, 1);
            return samples;
        }

        private static float Sine(float t, float hertz) => Mathf.Sin(2 * Mathf.PI * hertz * t);

        /// <summary>Filtered noise: a low softness hisses, a high one rumbles.</summary>
        private static Func<float> Noise(float softness, int seed)
        {
            var random = new System.Random(seed);
            float held = 0;
            return () => held = Mathf.Lerp((float)random.NextDouble() * 2 - 1, held, softness);
        }

        private static float[] Loop(string sound)
        {
            Func<float> low = Noise(0.985f, 1), mid = Noise(0.9f, 2), high = Noise(0.3f, 3);
            const float length = 6f;
            float[] samples;
            switch (sound)
            {
                case "wind": samples = Make(length, t => low() * (3.2f + 1.8f * Sine(t, 1 / 3f)) + mid() * 0.12f); break;
                case "engine": samples = Make(length, t => (Mathf.Repeat(t, 0.5f) < 0.12f ? mid() * 1.2f : 0) + Sine(t, 41) * 0.25f + low()); break;
                case "fire": samples = Make(length, t => low() * 4 + (high() > 0.93f ? high() * 0.7f : 0) + mid() * 0.35f); break;
                case "train": samples = Make(length, t => (Mathf.Repeat(t, 0.75f) < 0.08f || Mathf.Repeat(t + 0.55f, 0.75f) < 0.08f ? mid() * 1.3f : 0) + low() * 3); break;
                case "crickets": samples = Make(length, t => Sine(t, 4200) * (Mathf.Repeat(t, 1f) < 0.35f && Mathf.Repeat(t, 0.06f) < 0.03f ? 0.05f : 0) + low() * 0.8f); break;
                default: samples = Make(length, t => low() * 0.9f); break;
            }
            // Blend the end into the start so the loop has no click.
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
                samples[samples.Length - fade + i] = Mathf.Lerp(samples[samples.Length - fade + i], samples[i], i / (float)fade);
            return samples;
        }

        private static float[] Once(string sound)
        {
            Func<float> low = Noise(0.97f, 4), mid = Noise(0.85f, 5), high = Noise(0.2f, 6);
            switch (sound)
            {
                case "blast": return Make(3f, t => (low() * 7 + mid() * 1.5f + Sine(t, 38)) * Mathf.Exp(-t * 1.4f));
                case "gun": return Make(1.2f, t => (high() * 0.9f + low() * 5) * Mathf.Exp(-t * 9));
                case "crack": return Make(0.6f, t => (mid() * 2 + Sine(t, 160)) * Mathf.Exp(-t * 14));
                case "thud": return Make(0.7f, t => (Sine(t, 62) + low() * 2) * Mathf.Exp(-t * 9));
                case "bell": return Make(3f, t => (Sine(t, 523) + Sine(t, 787) * 0.6f + Sine(t, 1319) * 0.3f) * 0.35f * Mathf.Exp(-t * 1.3f));
                case "whistle": return Make(2f, t => (Sine(t, 554) + Sine(t, 659) + Sine(t, 740)) * 0.2f * Mathf.Clamp01(t * 6) * Mathf.Clamp01((2 - t) * 3));
                case "hymn": return Make(5f, t => (Sine(t, 196) + Sine(t, 247 + Sine(t, 5)) + Sine(t, 294)) * 0.16f * Mathf.Clamp01(t) * Mathf.Clamp01(5 - t));
                case "crowd": return Make(2.5f, t => mid() * 1.1f * (0.6f + 0.4f * Sine(t, 3)) * Mathf.Clamp01(t * 3) * Mathf.Clamp01(2.5f - t));
                case "gusher": return Make(4f, t => (low() * 5 + high() * 0.35f) * Mathf.Clamp01(t * 2) * Mathf.Clamp01(4 - t));
                case "pins": return Make(1.4f, t => (Mathf.Repeat(t * t * 9, 1f) < 0.2f ? mid() * 2 : 0) * Mathf.Exp(-t * 2.2f));
                case "water": return Make(1.6f, t => high() * 0.35f * Mathf.Exp(-t * 2) + low());
                case "door": return Make(0.5f, t => (Sine(t, 95) * 0.8f + mid()) * Mathf.Exp(-t * 12));
                default: return null;
            }
        }

        private static float[] Drone(float[] tones)
        {
            const float length = 16f;
            // Whole numbers of cycles, so the loop joins cleanly.
            return Make(length, t =>
            {
                float sum = 0;
                for (int i = 0; i < tones.Length; i++)
                {
                    float hertz = Mathf.Round(tones[i] * length) / length;
                    float swell = 0.55f + 0.45f * Sine(t, (i + 1) / length);
                    sum += (Sine(t, hertz) + 0.3f * Sine(t, hertz * 2) + 0.12f * Sine(t, hertz * 3)) * swell;
                }
                return sum * 0.55f / tones.Length;
            }, DroneRate);
        }
    }
}
