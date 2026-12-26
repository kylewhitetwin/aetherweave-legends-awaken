using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Heroes speak in "babble": made-up syllables in their own voice (see <see cref="VoiceSynth"/>).
    /// Pitch comes from each hero's voicePitch (Character Lab); rhythm, rasp and growl come from their personality.
    /// Played on the AudioManager's voice channel (Settings > Voices volume).
    /// </summary>
    public static partial class Voice
    {
        /// <summary>Owner, 26 Dec: the recorded voice pack was removed (the cast changed too much) and dialogue stays silent until
        /// new voices arrive: no typing blips and no townsfolk babble. Set true to bring the blips and babble back.</summary>
        public static bool SpeechSounds = false;
        const int Rate = 22050;
        const int CacheSize = 48;
        [AutoStaticsCleanup] static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        [AutoStaticsCleanup] static readonly List<string> order = new List<string>();

        /// <summary>The hero's voice: voicePitch sets the pitch and body size, personality sets the manner.</summary>
        public static VoiceProfile Profile(CharacterData c, float pitchMul = 1f)
        {
            var p = new VoiceProfile();
            float vp = c != null ? c.voicePitch : 1f;
            p.pitch = Mathf.Clamp(122f * vp, 80f, 200f) * pitchMul;
            p.size = Mathf.Lerp(1.12f, 0.92f, Mathf.InverseLerp(0.5f, 1.5f, vp)); // deep voices get bigger chests
            p.seed = c != null ? Hash(c.id) : 1;
            var pers = c != null ? c.personality : Personality.Honorable;
            switch (pers)
            {
                case Personality.Honorable: p.speed = 5.6f; p.breath = 0.12f; p.growl = 0.08f; p.melody = 1.8f; p.bright = 0.45f; break; // steady, measured
                case Personality.Fierce: p.speed = 5.3f; p.breath = 0.24f; p.growl = 0.38f; p.melody = 1.6f; p.bright = 0.35f; break; // gruff and booming
                case Personality.Brooding: p.speed = 7.4f; p.breath = 0.34f; p.growl = 0.12f; p.melody = 1.4f; p.bright = 0.6f; break; // clipped and raspy
                case Personality.Stoic: p.speed = 5.0f; p.breath = 0.2f; p.melody = 1.0f; p.bright = 0.4f; break; // flat and unhurried
                case Personality.Cheerful: p.speed = 8.4f; p.breath = 0.08f; p.melody = 4.2f; p.bright = 0.7f; break; // quick and sing-song
                case Personality.Gracious: p.speed = 5.8f; p.breath = 0.1f; p.melody = 3f; p.bright = 0.55f; p.slide = 0.8f; break; // smooth and lilting
                case Personality.Suave: p.speed = 5.1f; p.breath = 0.18f; p.growl = 0.05f; p.melody = 2.4f; p.bright = 0.45f; p.slide = 1.6f; break; // a slow drawl
                case Personality.Roguish: p.speed = 7.6f; p.breath = 0.18f; p.melody = 3.4f; p.bright = 0.6f; break; // quick and playful
            }
            // small personal differences so heroes who share a personality don't sound identical
            var r = new System.Random(p.seed);
            p.speed *= 0.92f + 0.16f * (float)r.NextDouble();
            p.pitch *= 0.96f + 0.08f * (float)r.NextDouble();
            return p;
        }

        /// <summary>
        /// A line of dialogue. Heroes speak only their recorded lines (Core/VoiceLines.cs: two tap lines, summon, battle cry, knockout, win); any other
        /// hero line stays silent so the caller shows the text blips. Townsfolk babble, about as long as the text takes to type.
        /// True when something is playing.
        /// </summary>
        public static bool Speak(CharacterData c, string text, VoiceMood mood = VoiceMood.Talk, float pitchMul = 1f)
        {
            if (c == null || AudioManager.I == null || !AudioManager.I.VoicesOn) return false;
            if (!VoiceLines.IsCitizen(c)) return VoiceLines.PlayText(c, text);
            if (!SpeechSounds) return false;
            var p = Profile(c, pitchMul);
            int chars = string.IsNullOrEmpty(text) ? 12 : StripTags(text).Length;
            float seconds = Mathf.Clamp(chars * 0.023f, 0.35f, 3.2f); // the typewriter speed
            int syl = Mathf.Clamp(Mathf.RoundToInt(seconds * p.speed), 2, 22);
            int seed = string.IsNullOrEmpty(text) ? Random.Range(0, 9999) : Hash(text);
            Play(c.id, p, syl, seed, mood, pitchMul);
            return true;
        }

        /// <summary>Babble on its own, for townsfolk; heroes use their recordings.</summary>
        public static void Babble(CharacterData c, VoiceMood mood, int syllables, int seed, float pitchMul = 1f)
        {
            if (c == null || AudioManager.I == null || !AudioManager.I.VoicesOn || !SpeechSounds) return;
            Play(c.id, Profile(c, pitchMul), syllables, seed, mood, pitchMul);
        }

        public static void Stop() { if (AudioManager.I != null) AudioManager.I.StopVoice(); }
        public static bool Speaking { get { return AudioManager.I != null && AudioManager.I.VoicePlaying; } }

        static void Play(string id, VoiceProfile p, int syl, int seed, VoiceMood mood, float pitchMul)
        {
            string key = id + "|" + mood + "|" + syl + "|" + seed + "|" + pitchMul.ToString("0.00");
            AudioClip clip;
            if (!cache.TryGetValue(key, out clip) || clip == null)
            {
                var data = VoiceSynth.Render(p, syl, seed, mood, Rate);
                clip = AudioClip.Create("voice_" + id, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                cache[key] = clip; order.Add(key);
                while (order.Count > CacheSize)
                {
                    AudioClip old;
                    if (cache.TryGetValue(order[0], out old) && old != null) Object.Destroy(old);
                    cache.Remove(order[0]); order.RemoveAt(0);
                }
            }
            AudioManager.I.PlayVoice(clip, mood == VoiceMood.Shout || mood == VoiceMood.Cry ? 1f : 0.85f);
        }

        /// <summary>The hero a story speaker name refers to, if any (for voicing).</summary>
        public static CharacterData Find(string name)
        {
            if (string.IsNullOrEmpty(name) || Game.DB == null) return null;
            foreach (var c in Game.DB.characters) if (c != null && (c.ShortName == name || c.displayName == name)) return c;
            return null;
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char ch in s) h = h * 31 + ch;
                return h & 0x7fffffff;
            }
        }

        public static string StripTags(string s)
        {
            if (s.IndexOf('<') < 0) return s;
            var sb = new System.Text.StringBuilder();
            bool tag = false;
            foreach (char ch in s) { if (ch == '<') tag = true; else if (ch == '>') tag = false; else if (!tag) sb.Append(ch); }
            return sb.ToString();
        }
    }
}
