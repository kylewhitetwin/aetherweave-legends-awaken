using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Nilo's Mural's two sounds, made in code: a soft wet brush, and the click of a clay pot. Stand-ins.</summary>
    public static class MuralSounds
    {
        const int Rate = 22050; [AutoStaticsCleanup] static AudioClip brush, pot;
        public static AudioClip Brush { get { if (brush == null) brush = Make("brush", 0.42f); return brush; } }
        public static AudioClip Pot { get { if (pot == null) pot = Make("pot", 0.22f); return pot; } }

        static AudioClip Make(string name, float seconds) { var d = Wave(name == "brush", seconds); var c = AudioClip.Create("mural_" + name, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }

        public static float[] Wave(bool brushing, float seconds)
        {
            var d = new float[(int)(Rate * seconds)]; var rng = new System.Random(5); float low = 0f, lower = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / seconds, n = (float)rng.NextDouble() * 2f - 1f;
                if (brushing) { low += (n - low) * (0.30f - 0.14f * k); lower += (low - lower) * 0.03f; float swell = Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.6f)); d[i] = (low - lower) * swell * swell * (0.8f + 0.2f * Mathf.Sin(t * 130f)) * 0.75f; }
                else d[i] = (Mathf.Sin(t * 2f * Mathf.PI * 690f) * Mathf.Exp(-t * 34f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 1710f) * Mathf.Exp(-t * 60f) + n * 0.25f * Mathf.Exp(-t * 240f)) * 0.42f;
            }
            return d;
        }
    }
}
