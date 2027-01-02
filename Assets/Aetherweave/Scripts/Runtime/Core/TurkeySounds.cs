using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Turkey Roundup's sounds, made from code: stand-ins. A clip of the same name in Resources/Audio/Turkeys ("gobble", "flap") takes its place.</summary>
    public static class TurkeySounds
    {
        const int Rate = 22050;
        [AutoStaticsCleanup] static AudioClip gobble, flap;
        public static AudioClip Gobble { get { return Get(ref gobble, "gobble", 0.75f); } }
        public static AudioClip Flap { get { return Get(ref flap, "flap", 0.3f); } }

        static AudioClip Get(ref AudioClip clip, string name, float seconds)
        {
            if (clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/Turkeys/" + name); if (clip != null) return clip;
            var d = new float[(int)(Rate * seconds)]; var rng = new System.Random(5); float phase = 0f, low = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / seconds;
                if (name == "gobble")   // a quick run of throaty notes, falling
                {
                    float beat = Mathf.Repeat(t * 13.5f, 1f), note = Mathf.Sin(beat * Mathf.PI); phase += 2f * Mathf.PI * (640f - 250f * k + 190f * note) / Rate;
                    d[i] = (Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase) + 0.35f * Mathf.Sin(3f * phase)) * note * note * Mathf.Min(1f, t * 40f) * (1f - k * 0.7f) * 0.38f;
                }
                else { low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.25f; d[i] = low * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 42f)), 3f) * (1f - k) * 1.3f; }
            }
            clip = AudioClip.Create("turkey_" + name, d.Length, 1, Rate, false); clip.SetData(d, 0); return clip;
        }
    }
}
