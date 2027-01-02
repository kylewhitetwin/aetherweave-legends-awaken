using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Drum Circle's sounds, made from code: stand-ins. A short clip of the same name in Resources/Audio/Drums ("low", "high", "rattle", "clap";
    /// mono, 22050 a second, not streamed) takes its place, in the circle's playing too. Play() mixes a whole beat into one clip, so that it is
    /// exactly in time.
    /// </summary>
    public static class DrumSounds
    {
        const int Rate = 22050;
        [NoAutoStaticsCleanup] static readonly string[] names = { "low", "high", "rattle", "clap" };
        [AutoStaticsCleanup] static Dictionary<string, float[]> waves; [AutoStaticsCleanup] static Dictionary<string, AudioClip> clips;

        static float[] Wave(string name)
        {
            if (waves == null) waves = new Dictionary<string, float[]>(); float[] d; if (waves.TryGetValue(name, out d)) return d;
            var clip = Resources.Load<AudioClip>("Audio/Drums/" + name);
            if (clip != null && clip.channels == 1) { d = new float[clip.samples]; clip.GetData(d, 0); } else d = Make(name);
            waves[name] = d; return d;
        }

        static float[] Make(string name)
        {
            var rng = new System.Random(name.Length * 7 + name[0]); float seconds = name == "low" ? 0.7f : name == "high" ? 0.4f : name == "rattle" ? 0.26f : 0.2f; var d = new float[(int)(Rate * seconds)]; float p1 = 0f, p2 = 0f, lp = 0f, hp = 0f, was = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, noise = (float)rng.NextDouble() * 2f - 1f;
                if (name == "low")   // a big skin: the fall of its pitch, and enough above it for a phone's small speaker
                {
                    float f = 84f + 70f * Mathf.Exp(-t * 22f); p1 += 2f * Mathf.PI * f / Rate; p2 += 2f * Mathf.PI * f * 2.14f / Rate; lp += (noise - lp) * 0.22f;
                    d[i] = Mathf.Sin(p1) * Mathf.Exp(-t * 6.5f) * 0.8f + Mathf.Sin(p2) * Mathf.Exp(-t * 12f) * 0.42f + lp * Mathf.Exp(-t * 70f) * 0.9f;
                }
                else if (name == "high")   // hollow wood
                {
                    p1 += 2f * Mathf.PI * 392f / Rate; p2 += 2f * Mathf.PI * 1043f / Rate; d[i] = Mathf.Sin(p1) * Mathf.Exp(-t * 15f) * 0.72f + Mathf.Sin(p2) * Mathf.Exp(-t * 38f) * 0.36f + noise * Mathf.Exp(-t * 260f) * 0.4f;
                }
                else if (name == "rattle") { hp = 0.72f * (hp + noise - was); was = noise; d[i] = hp * (Mathf.Exp(-t * 26f) * Mathf.Min(1f, t * 120f) + 0.75f * (t > 0.09f ? Mathf.Exp(-(t - 0.09f) * 30f) : 0f)) * 0.62f; }
                else { lp += (noise - lp) * 0.45f; hp = lp - was; was += (lp - was) * 0.12f; float e = 0f; for (int k = 0; k < 4; k++) { float s = t - k * 0.011f; if (s > 0f) e = Mathf.Max(e, Mathf.Exp(-s * (k == 3 ? 24f : 130f))); } d[i] = hp * e * 0.9f; }
            }
            return d;
        }

        /// <summary>One hit, at once (DrumGame.Low, High or Rattle).</summary>
        public static AudioClip Hit(int hit)
        {
            string n = names[Mathf.Clamp(hit, 0, 2)]; if (clips == null) clips = new Dictionary<string, AudioClip>(); AudioClip c; if (clips.TryGetValue(n, out c) && c != null) return c;
            var d = Wave(n); c = AudioClip.Create("drum_" + n, d.Length, 1, Rate, false); c.SetData(d, 0); clips[n] = c; return c;
        }

        static void Mix(float[] into, string name, float at, float loud)
        {
            var d = Wave(name); int from = (int)(at * Rate); for (int i = 0; i < d.Length && from + i < into.Length; i++) if (from + i >= 0) into[from + i] += d[i] * loud;
        }

        /// <summary>A reed flute's note, with breath in it.</summary>
        static void Flute(float[] into, float at, float secs, float hz, float loud, System.Random rng)
        {
            int from = (int)(at * Rate), n = (int)(secs * Rate); float p = 0f, air = 0f;
            for (int i = 0; i < n && from + i < into.Length; i++)
            {
                float t = i / (float)Rate, e = Mathf.Min(1f, t * 16f) * Mathf.Min(1f, (secs - t) * 12f); p += 2f * Mathf.PI * hz * (1f + 0.007f * Mathf.Sin(t * 33f) * Mathf.Min(1f, t * 4f)) / Rate; air += ((float)rng.NextDouble() * 2f - 1f - air) * 0.3f;
                into[from + i] += (Mathf.Sin(p) + 0.22f * Mathf.Sin(2f * p) + 0.08f * Mathf.Sin(3f * p) + air * 0.16f) * e * loud;
            }
        }

        [NoAutoStaticsCleanup] static readonly float[] scale = { 440f, 523.25f, 587.33f, 659.26f, 783.99f, 880f, 1046.5f };

        /// <summary>
        /// A beat as one piece, played so many times over, with as much of the circle as has joined in: the rattle on the beat (1), the flute (2),
        /// clapping between (3), a second flute (5), all clapping (6), a deep drum under it (7).
        /// </summary>
        public static float[] Render(List<DrumGame.Note> beat, float second, int times, int circle, int tune)
        {
            float last = beat.Count > 0 ? beat[beat.Count - 1].at : 0f; int bar = Mathf.Max(4, Mathf.CeilToInt((last + 1f) / 2f) * 2); float length = (times > 1 || circle > 0 ? bar * times : last) * second + 0.75f; var d = new float[(int)(length * Rate)]; var rng = new System.Random(tune);
            for (int t = 0; t < times; t++)
            {
                float from = t * bar * second;
                foreach (var n in beat) { float at = from + n.at * second; if (n.hit != DrumGame.High && n.hit != DrumGame.Rattle) Mix(d, "low", at, 0.8f); if (n.hit == DrumGame.High || n.hit == DrumGame.Both) Mix(d, "high", at, 0.66f); if (n.hit == DrumGame.Rattle) Mix(d, "rattle", at, 0.8f); }
                for (int b = 0; b < bar && circle > 0; b++)
                {
                    float at = from + b * second; Mix(d, "rattle", at, 0.3f); Mix(d, "rattle", at + second * 0.5f, 0.17f);
                    if (circle >= 3 && b % 2 == 1) Mix(d, "clap", at, circle >= 6 ? 0.8f : 0.5f); if (circle >= 6) { Mix(d, "clap", at + 0.018f, 0.35f); if (b % 4 == 3) Mix(d, "clap", at + second * 0.5f, 0.5f); } if (circle >= 7 && b % 2 == 0) Mix(d, "low", at, 0.42f);
                }
            }
            if (circle >= 2)
            {
                int at = 2; var tuneRng = new System.Random(tune * 31 + 7); int bars = bar * times;
                for (int b = 0; b < bars; b++) { if (b % 4 == 3 && tuneRng.NextDouble() < 0.5) continue; at = Mathf.Clamp(at + tuneRng.Next(-2, 3), 0, 4); if (b == bars - 1) at = 0; bool two = tuneRng.NextDouble() < 0.35; Flute(d, b * second, second * (two ? 0.46f : 0.9f), scale[at], 0.13f, rng); if (two) Flute(d, (b + 0.5f) * second, second * 0.44f, scale[Mathf.Min(6, at + 1)], 0.12f, rng); if (circle >= 5) Flute(d, b * second, second * 0.9f, scale[Mathf.Min(6, at + 2)], 0.07f, rng); }
            }
            for (int i = 0; i < d.Length; i++) { float x = d[i] * 0.95f; d[i] = x / (1f + Mathf.Abs(x) * 0.42f); }   // soft at the top: never harsh when everyone plays
            return d;
        }

        public static AudioClip Play(List<DrumGame.Note> beat, float second, int times, int circle, int tune)
        {
            var d = Render(beat, second, times, circle, tune); var c = AudioClip.Create("drum_circle", d.Length, 1, Rate, false); c.SetData(d, 0); return c;
        }
        /// <summary>How long the circle's playing lasts, in beats.</summary>
        public static int Bar(List<DrumGame.Note> beat) { float last = beat.Count > 0 ? beat[beat.Count - 1].at : 0f; return Mathf.Max(4, Mathf.CeilToInt((last + 1f) / 2f) * 2); }
    }
}
