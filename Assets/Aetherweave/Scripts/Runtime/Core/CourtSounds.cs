using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The ball court's sounds, made from code: stand-ins until Kyle has recordings. A clip of the same name in Resources/Audio/Court
    /// ("thud", "chime", "ring", "cheer", "groan", "crowd") takes its place.</summary>
    public static class CourtSounds
    {
        const int Rate = 22050;
        [AutoStaticsCleanup] static AudioClip thud, chime, ring, cheer, groan, crowd;

        public static AudioClip Thud { get { return Get(ref thud, "thud", 0.28f); } }
        public static AudioClip Chime { get { return Get(ref chime, "chime", 0.7f); } }
        public static AudioClip Ring { get { return Get(ref ring, "ring", 1.3f); } }
        public static AudioClip Cheer { get { return Get(ref cheer, "cheer", 2.2f); } }
        public static AudioClip Groan { get { return Get(ref groan, "groan", 1.1f); } }
        public static AudioClip Crowd { get { return Get(ref crowd, "crowd", 4f); } }

        static AudioClip Get(ref AudioClip clip, string name, float seconds)
        {
            if (clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/Court/" + name);
            if (clip != null) return clip;
            var d = new float[(int)(Rate * seconds)];
            if (name == "thud") ThudInto(d);
            else if (name == "chime") Bell(d, 0f, 660f, 0.5f);
            else if (name == "ring") { Bell(d, 0f, 523f, 0.35f); Bell(d, 0.09f, 659f, 0.35f); Bell(d, 0.18f, 784f, 0.35f); Bell(d, 0.27f, 1047f, 0.35f); }
            else if (name == "cheer") { Voices(d, 850f, 0.9f, 5); for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] *= Mathf.Min(1f, t * 7f) * Mathf.Min(1f, (seconds - t) * 0.9f); } }
            else if (name == "groan") { Voices(d, 300f, 0.7f, 6); for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] *= Mathf.Min(1f, t * 9f) * Mathf.Min(1f, (seconds - t) * 1.8f); } }
            else Voices(d, 500f, 0.5f, 7);
            clip = AudioClip.Create("court_" + name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        static void ThudInto(float[] d)
        {
            var rng = new System.Random(11); float low = 0f, phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * (48f + 110f * Mathf.Exp(-t * 26f)) / Rate;
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.3f;
                d[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 15f) * 0.85f + low * Mathf.Exp(-t * 60f) * 0.7f;
            }
        }

        static void Bell(float[] d, float at, float hz, float loud)
        {
            for (int i = (int)(at * Rate); i < d.Length; i++)
            {
                float t = i / (float)Rate - at;
                d[i] += (Mathf.Sin(2f * Mathf.PI * hz * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * hz * 2.76f * t) * Mathf.Exp(-t * 6f)) * Mathf.Exp(-t * 5.5f) * Mathf.Min(1f, t * 300f) * loud;
            }
        }

        /// <summary>A crowd: noise round the pitch of voices, in layers that rise and fall by themselves. Ends where it began, so it loops.</summary>
        static void Voices(float[] d, float hz, float loud, int seed)
        {
            var rng = new System.Random(seed); float top = 0f;
            for (int layer = 0; layer < 4; layer++)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * hz * (0.75f + layer * 0.28f) / Rate), low = 0f, band = 0f, turn = (float)rng.NextDouble() * 6f; int waves = 2 + layer;
                for (int i = 0; i < d.Length; i++)
                {
                    float noise = (float)rng.NextDouble() * 2f - 1f;
                    low += f * band; band += f * (noise - low - 0.5f * band);
                    d[i] += band * (0.65f + 0.35f * Mathf.Sin(turn + 2f * Mathf.PI * waves * i / d.Length)) / (1f + layer * 0.4f);
                }
            }
            int fade = Mathf.Min(d.Length / 4, Rate / 8);   // the seam of the loop
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[d.Length - fade + i] = d[d.Length - fade + i] * (1f - k) + d[fade - 1 - i] * k; }
            for (int i = 0; i < d.Length; i++) top = Mathf.Max(top, Mathf.Abs(d[i]));
            for (int i = 0; i < d.Length; i++) d[i] *= loud / Mathf.Max(0.001f, top);
        }
    }
}
