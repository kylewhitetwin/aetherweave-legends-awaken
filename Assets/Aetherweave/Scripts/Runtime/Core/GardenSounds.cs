using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Thirsty Garden's sounds, made in code: clay on clay, running water, a hop and a splash. Stand-ins.</summary>
    public static class GardenSounds
    {
        const int Rate = 22050; [AutoStaticsCleanup] static Dictionary<string, AudioClip> made;
        public static AudioClip Slide { get { return Get("slide"); } }
        public static AudioClip Water { get { return Get("water"); } }
        public static AudioClip Hop { get { return Get("hop"); } }
        public static AudioClip Splash { get { return Get("splash"); } }

        static AudioClip Get(string name)
        {
            if (made == null) made = new Dictionary<string, AudioClip>(); AudioClip c; if (made.TryGetValue(name, out c) && c != null) return c;
            var d = Wave(name); c = AudioClip.Create("garden_" + name, d.Length, 1, Rate, false); c.SetData(d, 0); made[name] = c; return c;
        }

        public static float[] Wave(string name)
        {
            float seconds = name == "slide" ? 0.2f : name == "water" ? 1.3f : name == "hop" ? 0.2f : 0.7f; var d = new float[(int)(Rate * seconds)]; var rng = new System.Random(8); float low = 0f, lower = 0f, phase = 0f;
            if (name == "water" || name == "splash")   // many small drops, each a short rising note
                for (int n = name == "water" ? 34 : 20; n > 0; n--)
                {
                    int at = (int)(rng.NextDouble() * d.Length * (name == "water" ? 0.9 : 0.6)); float f = 420f + 900f * (float)rng.NextDouble(), ph = 0f, loud = 0.05f + 0.09f * (float)rng.NextDouble();
                    for (int i = 0; i < 1500 && at + i < d.Length; i++) { float t = i / (float)Rate; ph += 2f * Mathf.PI * f * (1f + 7f * t) / Rate; d[at + i] += Mathf.Sin(ph) * loud * Mathf.Min(1f, t * 600f) * Mathf.Exp(-t * 55f); }
                }
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / seconds, n = (float)rng.NextDouble() * 2f - 1f; low += (n - low) * 0.3f; lower += (low - lower) * 0.05f; float band = low - lower;
                if (name == "slide") d[i] = (band * 0.6f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.25f)) + Mathf.Sin(t * 2f * Mathf.PI * 310f) * 0.35f * Mathf.Exp(-Mathf.Abs(k - 0.82f) * 40f));
                else if (name == "water") d[i] += band * 0.16f * Mathf.Sin(Mathf.PI * k);
                else if (name == "hop") { phase += 2f * Mathf.PI * (260f + 420f * k) / Rate; d[i] = Mathf.Sin(phase) * 0.35f * Mathf.Sin(Mathf.PI * k) * (1f - 0.5f * k); }
                else d[i] += band * 1.1f * Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 7f);
            }
            return d;
        }
    }
}
