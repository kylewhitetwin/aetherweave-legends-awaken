using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The heroes' recorded voice lines (owner's pack, 20 Dec; trimmed to six per hero, owner 23 Dec):
    /// Resources/Voice/Lines/&lt;hero id&gt;/&lt;hero id&gt;_&lt;kind&gt;.mp3, kinds tap1, tap2, summon (about 3 seconds), skill (his battle
    /// cry, also played for hits), ko, win. No ultimate lines: each ultimate video carries its own voice. A line of text plays
    /// its recording when it is his first or second tap line; greetings and his other tap lines show as text with the blips.
    /// Clips load the first time they play.
    /// Owner, 26 Dec: the December pack was removed (the cast changed too much). The system stays as it is: drop a new pack
    /// into Resources/Voice/Lines and it plays again. Until then every line is text only (and silent: Voice.SpeechSounds).
    /// </summary>
    public static partial class VoiceLines
    {
        public static readonly string[] Kinds = { "tap1", "tap2", "summon", "skill", "ko", "win" };
        /// <summary>Taps with a recording (his first two tap lines).</summary>
        public const int RecordedTaps = 2;
        [AutoStaticsCleanup] static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        [AutoStaticsCleanup] static readonly Dictionary<string, float> lastHit = new Dictionary<string, float>();

        public static string Path(string heroId, string kind) { return "Voice/Lines/" + heroId + "/" + heroId + "_" + kind; }

        /// <summary>Townsfolk voices (Citizens.Voice) have no recordings and keep the babble voice.</summary>
        /// <summary>Heroes whose old recordings no longer play (Kyle, 27 Dec: Tezca, Tochin and Mazatl; the voices don't fit them
        /// now). Their other forms are silent too. Take an id out once he has new recordings.</summary>
        static readonly HashSet<string> Silenced = new HashSet<string> { "tezca", "pip", "rowan" };
        static bool IsSilenced(CharacterData c) { return Silenced.Contains(c.id) || (!string.IsNullOrEmpty(c.formOf) && Silenced.Contains(c.formOf)); }

        public static bool IsCitizen(CharacterData c) { return c != null && c.id != null && c.id.StartsWith("citizen_"); }

        public static AudioClip Clip(CharacterData c, string kind)
        {
            if (c == null || string.IsNullOrEmpty(c.id) || string.IsNullOrEmpty(kind) || IsCitizen(c) || IsSilenced(c)) return null;
            string key = c.id + "_" + kind;
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip))
            {
                clip = Resources.Load<AudioClip>(Path(c.id, kind));
                // a young form without recordings of his own speaks with his card's voice (the prince: Tezca's clips)
                if (clip == null && !string.IsNullOrEmpty(c.formOf) && !c.adult) clip = Resources.Load<AudioClip>(Path(c.formOf, kind));
                clips[key] = clip;   // a missing clip is remembered too, so it isn't looked up again
            }
            return clip;
        }

        public static bool Has(CharacterData c, string kind) { return Clip(c, kind) != null; }

        /// <summary>Plays one of his lines by kind. False when voices are off or he has no such recording.</summary>
        public static bool Play(CharacterData c, string kind)
        {
            if (AudioManager.I == null || !AudioManager.I.VoicesOn) return false;
            var clip = Clip(c, kind);
            if (clip == null) return false;
            AudioManager.I.PlayVoice(clip, 1f, DuckFor(kind));
            return true;
        }

        /// <summary>The mix rule for a kind of line: battle barks duck music less and effects too; everything else (taps,
        /// greetings, summon lines) is dialogue. In a summon intro the screen has already faded the music out by hand
        /// (AudioManager.Duck), and the dialogue duck stacks on that without changing it.</summary>
        public static VoiceDuck DuckFor(string kind)
        {
            switch (kind)
            {
                case "skill": case "hit": case "ko": case "win": return VoiceDuck.Bark;
            }
            return VoiceDuck.Dialogue;
        }

        /// <summary>Which recording says this text: his first or second tap line. Null when none does.</summary>
        public static string KindFor(CharacterData c, string text)
        {
            if (c == null || string.IsNullOrEmpty(text) || IsCitizen(c)) return null;
            string t = Norm(text);
            if (c.tapLines != null)
                for (int i = 0; i < c.tapLines.Count && i < RecordedTaps; i++)
                    if (Norm(c.tapLines[i]) == t) return "tap" + (i + 1);
            return null;   // greetings and later tap lines are text only (23 Dec)
        }

        /// <summary>Plays the recording of this line of text, if he has one.</summary>
        public static bool PlayText(CharacterData c, string text) { return Play(c, KindFor(c, text)); }

        // ---- battle: skill every time, hits about one in three with a cooldown, knockouts and victory every time ----

        public static void Skill(CharacterData c) { Play(c, "skill"); }
        public static void KO(CharacterData c) { Play(c, "ko"); }
        public static void Win(CharacterData c) { Play(c, "win"); }

        public static void Hit(CharacterData c)
        {
            if (c == null || AudioManager.I == null || AudioManager.I.VoicePlaying) return;   // never cuts off another line
            float last;
            if (lastHit.TryGetValue(c.id, out last) && Time.unscaledTime - last < 4f) return;
            if (Random.value > 0.34f) return;
            if (Play(c, "skill")) lastHit[c.id] = Time.unscaledTime;   // one battle cry for skills and hits (23 Dec)
        }

        static string Norm(string s)
        {
            s = Voice.StripTags(s).Replace('\u2019', '\'').Replace('\u2018', '\'').Replace('\u201C', '"').Replace('\u201D', '"').Replace("\u2026", "...");
            return s.Trim();
        }
    }
}
