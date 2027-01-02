using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Fishing's small sounds, made in code like the ball court's (CourtSounds); a file of the same name in Resources/Audio/Fishing
    /// replaces one: cast, plop, nibble, bite, hook, fight, dive, lost, caught.</summary>
    public static class FishingSounds
    {
        const int Rate = 22050;
        [AutoStaticsCleanup] static Dictionary<string, AudioClip> made;

        public static AudioClip Get(string name)
        {
            if (made == null) made = new Dictionary<string, AudioClip>();
            AudioClip c; if (made.TryGetValue(name, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/Fishing/" + name);
            if (c == null)
            {
                var d = new float[(int)(Rate * (name == "caught" ? 0.75f : name == "dive" ? 0.6f : 0.35f))];
                switch (name)
                {
                    case "cast": Hiss(d, 0f, 0.3f, 0.22f); break;
                    case "plop": Tone(d, 0f, 420f, 110f, 0.16f, 0.5f); Hiss(d, 0f, 0.14f, 0.15f); break;
                    case "nibble": Tone(d, 0f, 700f, 500f, 0.06f, 0.25f); break;
                    case "bite": Tone(d, 0f, 260f, 70f, 0.3f, 0.7f); Hiss(d, 0f, 0.22f, 0.25f); break;
                    case "hook": Tone(d, 0f, 300f, 600f, 0.15f, 0.35f); break;
                    case "fight": Hiss(d, 0f, 0.3f, 0.3f); Tone(d, 0f, 180f, 90f, 0.25f, 0.3f); break;
                    case "dive": Tone(d, 0f, 200f, 60f, 0.4f, 0.6f); Hiss(d, 0f, 0.55f, 0.4f); break;
                    case "lost": Tone(d, 0f, 300f, 90f, 0.3f, 0.35f); break;
                    default: Tone(d, 0f, 523f, 523f, 0.3f, 0.3f); Tone(d, 0.13f, 659f, 659f, 0.3f, 0.3f); Tone(d, 0.26f, 784f, 784f, 0.45f, 0.35f); break;
                }
                c = AudioClip.Create("fishing_" + name, d.Length, 1, Rate, false); c.SetData(d, 0);
            }
            made[name] = c; return c;
        }

        /// <summary>A note sliding from one pitch to another as it dies away.</summary>
        static void Tone(float[] d, float at, float from, float to, float seconds, float loud)
        {
            double phase = 0; int start = (int)(at * Rate), n = (int)(seconds * Rate);
            for (int i = 0; i < n && start + i < d.Length; i++)
            {
                float k = i / (float)n; phase += 2.0 * System.Math.PI * Mathf.Lerp(from, to, k) / Rate;
                d[start + i] += (float)System.Math.Sin(phase) * loud * (1f - k) * (1f - k) * Mathf.Min(1f, i / 60f);
            }
        }

        /// <summary>Water: soft noise that fades.</summary>
        static void Hiss(float[] d, float at, float seconds, float loud)
        {
            var r = new System.Random(7); float low = 0f; int start = (int)(at * Rate), n = (int)(seconds * Rate);
            for (int i = 0; i < n && start + i < d.Length; i++) { float k = i / (float)n; low += ((float)r.NextDouble() * 2f - 1f - low) * 0.22f; d[start + i] += low * loud * 2f * (1f - k) * (1f - k) * Mathf.Min(1f, i / 200f); }
        }
    }
}
