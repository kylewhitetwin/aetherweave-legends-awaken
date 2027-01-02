using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Thirsty Garden in Mazātl's Herb Garden (Kyle, 1 Jan 2027): ten gardens, each in two halves. You slide the channels until every bed has its
    /// water, which fills the pond behind them; then Mazātl crosses that over the lily pads with every herb. No clock, no losing. The puzzles' rules
    /// are in GardenPuzzles, the gardens in Resources/Hearth/Garden/gardens.txt; here is what you have done, and Mazātl's lines.
    /// </summary>
    public static class ThirstyGarden
    {
        [AutoStaticsCleanup] static List<Garden> gardens;
        public static List<Garden> All { get { if (gardens == null) { var t = Resources.Load<TextAsset>("Hearth/Garden/gardens"); gardens = t == null ? new List<Garden>() : Garden.Read(t.text); } return gardens; } }
        /// <summary>Mazātl, if you have him.</summary>
        public static CharacterData Mazatl { get { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == "rowan"); } }

        // ---------- what he says ----------

        public const string Thirsty = "Who's thirsty? Everybody. Everybody's thirsty.", Drinking = "Listen! They're drinking.", Lighter = "Deep breath. I'm lighter than I look.", Splash = "Brr! Again!",
            Across = "I got all of them! Only my tail is wet.", Last = "Every bed, every herb. I think they know your name now.", TakeBack = "I'd put that last one back.", NoWay = "No way over from here. Let's go back a hop.",
            Muddy = "Oh no, it's gone all muddy.", WrongWater = "That's not their water. They're very particular.", WetCactus = "He's getting wet! He hates that!";
        public static string Hello(int n) { return n == 0 ? "Slide the tiles and let the water through!" : n == 3 ? "The grey stones won't budge. I asked nicely." : n == 6 ? "The cactus says no, thank you. Not a drop!" : n == 7 ? "Warm water for the marigolds. Don't let the two mix." : n == 9 ? "The big one. I've been saving it for you." : Thirsty; }
        public static string PondHello(int n) { return n == 0 ? "The leaves sink behind me. Pick me a good way!" : n == 3 ? "The big leaves hold me twice." : n == 6 ? "The brown leaves wander off after every hop." : Lighter; }

        // ---------- what you have done ----------

        static List<GardenSave> Kept
        {
            get
            {
                if (GameLab.On) { if (GameLab.Gardens == null) GameLab.Gardens = new List<GardenSave>(); return GameLab.Gardens; }
                if (Game.Save.gardens == null) Game.Save.gardens = new List<GardenSave>(); return Game.Save.gardens;
            }
        }
        static GardenSave Of(int n) { return Kept.Find(g => g.n == n); }
        static GardenSave Make(int n) { var g = Of(n); if (g == null) Kept.Add(g = new GardenSave { n = n }); return g; }
        public static bool Done(int n) { var g = Of(n); return g != null && g.done; }
        /// <summary>The water is through and the pond still waits.</summary>
        public static bool Watered(int n) { var g = Of(n); return g != null && g.watered; }
        public static bool Open(int n) { return n == 0 || GameLab.On || Done(n - 1); }

        public static void Water(int n) { Make(n).watered = true; if (!GameLab.On) Game.Commit(); }

        /// <summary>The bond with Mazātl for the day's first finished garden, new or old.</summary>
        public const int GardenBond = 30;
        public static string Finish(int n)
        {
            var g = Make(n); g.done = true; g.watered = false; if (GameLab.On) return ""; string says = ""; var c = Mazatl;
            if (c != null && Game.Save.gardenDay != Game.Today)
            {
                Game.Save.gardenDay = Game.Today; var own = Game.Owned(c.id);
                if (own != null && own.bond < Game.BondCap(own.id)) { bool up = Game.AddBond(c.id, GardenBond); says = "+" + GardenBond + " bond with " + c.ShortName + (up ? ". It rose to " + own.bond + "!" : "."); }
            }
            Game.Commit(); return says;
        }
    }
}
