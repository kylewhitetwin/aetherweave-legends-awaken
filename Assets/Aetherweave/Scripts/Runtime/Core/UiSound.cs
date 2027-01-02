using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What a button sounds like (Kyle, 1 Jan 2027: he chose C, gourd and seeds; Tools/art/stage3d/button_sounds.py). Four short sounds:
    /// tap (any button), back (close, cancel, go back), big (start a fight, summon, buy, yes to a question) and no (not allowed).
    /// A press makes one sound: when a tap turns out to be refused, the "no" takes the tap's place. Tapping the empty screen is silent.
    /// The moves in a fight make no button sound; the blow has its own.
    /// </summary>
    public static class UiSound
    {
        public const string Tap = "tap", Back = "back", Big = "big", No = "no";
        const float Loud = 0.75f;   // beside the other effects, as he heard it
        [AutoStaticsCleanup] static int frame = -1, rank;
        [AutoStaticsCleanup] static AudioSource last;

        static readonly string[] Backs = { "close", "cancel", "back", "back to the fight", "x", "×", "later", "bye", "see you later", "not now", "no", "stop", "retreat", "quit to home", "hide" };
        static readonly string[] Bigs = { "summon", "start", "start battle", "battle", "begin", "buy", "fight", "fight again", "trial battle", "challenge", "challenge again", "play again" };
        static readonly string[] BigStarts = { "summon ×", "buy ", "fight floor", "1 summon ticket", "forge ×" };

        /// <summary>The sound for a button with these words on it.</summary>
        public static string Of(string label)
        {
            if (string.IsNullOrEmpty(label)) return Tap;
            string l = label; int cut = l.IndexOf('\n'); if (cut > 0) l = l.Substring(0, cut);
            cut = l.IndexOf('<'); if (cut > 0) l = l.Substring(0, cut);
            l = l.Trim().ToLowerInvariant();
            if (l.Length > 1 && l[0] == '‹') return Back;   // "‹ City"; a lone ‹ only turns a page
            if (Array.IndexOf(Backs, l) >= 0) return Back;
            if (l == "buy seeds") return Tap;   // a tab
            if (Array.IndexOf(Bigs, l) >= 0) return Big;
            foreach (var s in BigStarts) if ((l + " ").StartsWith(s, StringComparison.Ordinal)) return Big;
            return Tap;
        }

        static int Rank(string kind) { return kind == No ? 3 : kind == Big ? 2 : kind == Back ? 1 : 0; }

        public static void Play(string kind)
        {
            var am = AudioManager.I; if (am == null) return;
            int r = Rank(kind);
            if (frame == Time.frameCount) { if (r <= rank) return; if (last != null) last.Stop(); }   // one press, one sound
            var clip = Resources.Load<AudioClip>("Audio/UI/button_" + kind); if (clip == null) return;
            frame = Time.frameCount; rank = r; last = am.PlayClip(clip, Loud);
        }
    }
}
