using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The minigame lab (Kyle, 1 Jan 2027), only in Test mode (Settings > Testing): every minigame in one place, with its place, hour, friend and
    /// dials for the feel. Nothing played from here counts: no bond, prizes, records or fish (the games ask On). When a dial feels right, Kyle
    /// sends its number and it becomes the game's own; every dial at 50 is the game as it is.
    /// </summary>
    public static class GameLab
    {
        /// <summary>A game started from the lab is being played.</summary>
        [AutoStaticsCleanup] public static bool On;

        public class Dial { public string key, name; public Dial(string key, string name) { this.key = key; this.name = name; } }

        [NoAutoStaticsCleanup] public static readonly Dial[] FishDials = { new Dial("fish.fight", "Fight"), new Dial("fish.tap", "Time to tap"), new Dial("fish.reel", "Reel speed"), new Dial("fish.rare", "Rare fish") };
        [NoAutoStaticsCleanup] public static readonly Dial[] CourtDials = { new Dial("court.speed", "Ball speed"), new Dial("court.window", "Easy timing") };

        [NoAutoStaticsCleanup] public static readonly Dial[] BeanDials = { new Dial("beans.habit", "Habits"), new Dial("beans.look", "Time to look"), new Dial("beans.bold", "Bluffing"), new Dial("beans.speed", "Speed") };
        [NoAutoStaticsCleanup] public static readonly Dial[] TurkeyDials = { new Dial("turkey.quick", "Turkey speed"), new Dial("turkey.fright", "Your reach"), new Dial("turkey.captain", "Captain\u2019s mischief"), new Dial("turkey.time", "Time") };
        [NoAutoStaticsCleanup] public static readonly Dial[] CupsDials = { new Dial("cups.speed", "Speed"), new Dial("cups.swaps", "Swaps"), new Dial("cups.cheat", "Cheating"), new Dial("cups.show", "How clearly it shows") };
        [NoAutoStaticsCleanup] public static readonly Dial[] DrumDials = { new Dial("drum.speed", "Speed"), new Dial("drum.ease", "Easy timing"), new Dial("drum.long", "Length"), new Dial("drum.band", "Band loudness") };
        [NoAutoStaticsCleanup] public static readonly Dial[] MuralDials = { new Dial("mural.spread", "Paint speed"), new Dial("mural.reach", "Your reach"), new Dial("mural.size", "Number size") };
        [NoAutoStaticsCleanup] public static readonly Dial[] GardenDials = { new Dial("garden.slide", "Slide speed"), new Dial("garden.water", "Water speed"), new Dial("garden.hop", "Hop speed") };

        /// <summary>Where a dial stands, 0 to 1; 0.5 is the game as it is.</summary>
        public static float Set(string key) { return PlayerPrefs.GetFloat("aw.lab." + key, 0.5f); }
        public static void Put(string key, float v) { PlayerPrefs.SetFloat("aw.lab." + key, Mathf.Clamp01(v)); }

        /// <summary>What a dial does to the game's number: half at 0, as it is at 50, twice at 100. Always 1 outside the lab.</summary>
        public static float By(string key) { return On ? Times(Set(key)) : 1f; }
        public static float Times(float v) { return Mathf.Pow(2f, (Mathf.Clamp01(v) - 0.5f) * 2f); }

        /// <summary>The dials in words, to send on.</summary>
        public static string Words(string game, Dial[] dials)
        {
            var l = new List<string>(); foreach (var d in dials) l.Add(d.name + " " + Mathf.RoundToInt(Set(d.key) * 100f));
            return game + ": " + string.Join(", ", l.ToArray());
        }

        // ---------- fishing's own book, place and friend while in the lab ----------

        [AutoStaticsCleanup] public static List<FishLog> Fish;
        [AutoStaticsCleanup] public static int Spot; [AutoStaticsCleanup] public static string Pal = "";
        /// <summary>What was noticed at Liar's Beans in the lab, and whether it has explained itself there.</summary>
        [AutoStaticsCleanup] public static List<BeanNote> Beans; [AutoStaticsCleanup] public static bool BeansTaught;
        /// <summary>The gardens you watered and crossed in the lab.</summary>
        [AutoStaticsCleanup] public static List<GardenSave> Gardens;
        /// <summary>What you painted with Nilo in the lab.</summary>
        [AutoStaticsCleanup] public static List<MuralSave> Murals;
        /// <summary>With whom you finished a song at the Drum Circle in the lab.</summary>
        [AutoStaticsCleanup] public static List<string> Songs;
        /// <summary>Whom you beat at Follow the Bean in the lab.</summary>
        [AutoStaticsCleanup] public static List<string> Cups;
        /// <summary>Turkey Roundup's best times in the lab.</summary>
        [AutoStaticsCleanup] public static List<float> Turkeys;
        /// <summary>The hour it plays at (-1: the clock's).</summary>
        [AutoStaticsCleanup] public static int Hour = -1;

        // ---------- the way in and back ----------

        [AutoStaticsCleanup] static int hourWas = -1;
        public static void Play(ScreenId id, object arg)
        {
            if (!On) hourWas = HearthCity.TestHour; On = true; if (id == ScreenId.Fishing) HearthCity.TestHour = Hour;
            GameRoot.I.Navigate(id, arg);
        }

        public static void Leave() { if (On) HearthCity.TestHour = hourWas; On = false; }

        static bool IsGame(ScreenId id) { return id == ScreenId.Fishing || id == ScreenId.BallCourt || id == ScreenId.LiarsBeans || id == ScreenId.TurkeyRoundup || id == ScreenId.FollowTheBean || id == ScreenId.DrumCircle || id == ScreenId.Mural || id == ScreenId.ThirstyGarden || id == ScreenId.EventGame; }

        /// <summary>GameRoot.Navigate asks here first: a game started from the lab goes back to it, and going anywhere else ends the lab.</summary>
        public static void Route(ref ScreenId id, ref object arg, ScreenId current)
        {
            if (id == ScreenId.GameLab) { Leave(); if (!TestMode.On) { id = ScreenId.Home; arg = null; } return; }
            if (!On || IsGame(id)) return;
            bool back = IsGame(current) && (id == ScreenId.HearthMap || id == ScreenId.CityPlace || id == ScreenId.Event || id == ScreenId.Events || id == ScreenId.Interact);
            Leave(); if (back) { id = ScreenId.GameLab; arg = null; }
        }
    }
}
