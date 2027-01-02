using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The minigames on the Hearth's city map (Kyle, 2 Jan 2027: "put all of these into the hearth city map with icons. This is how you access
    /// them"). Each has a badge of its own beside the place it is played at (Resources/UI/City/game_&lt;id&gt;, Tools/art/mapgames), and a tap opens
    /// it at once, whoever is at the place. A badge shows only when you have the heroes the game needs. A new minigame adds a line here.
    /// </summary>
    public static class HearthGames
    {
        public class Game { public string id, name, place; public ScreenId screen; public object arg; public Vector2 at; public Func<bool> open;
            public string Icon { get { return "UI/City/game_" + id; } } }

        static Game G(string id, string name, string place, float x, float z, ScreenId screen, Func<bool> open, object arg = null) { return new Game { id = id, name = name, place = place, at = new Vector2(x, z), screen = screen, open = open, arg = arg }; }

        [NoAutoStaticsCleanup] static readonly List<Game> all = new List<Game>
        {
            G("fishing", "Fishing", "dock", 98f, 110f, ScreenId.Fishing, () => true, "dock"),
            G("court", "Ball Court", "court", 21f, -88f, ScreenId.BallCourt, () => true),
            G("beans", "Liar's Beans", "tavern", -66f, 18f, ScreenId.LiarsBeans, () => LiarsBeans.Open),
            G("cups", "Follow the Bean", "tavern", -42f, 30f, ScreenId.FollowTheBean, () => FollowTheBean.Ladder().Count > 0),
            G("turkey", "Turkey Roundup", "courtyard", 22f, 52f, ScreenId.TurkeyRoundup, () => TurkeyRoundup.Tochin != null),
            G("drums", "Drum Circle", "steps", 18f, -117f, ScreenId.DrumCircle, () => DrumCircle.Ladder().Count > 0),
            G("mural", "Nilo's Mural", "mural", 6f, -32f, ScreenId.Mural, () => NilosMural.Nilo != null),
            G("garden", "Thirsty Garden", "herbs", -148f, -28f, ScreenId.ThirstyGarden, () => ThirstyGarden.Mazatl != null),
        };
        public static List<Game> All { get { return all; } }
        /// <summary>The ones you can play now.</summary>
        public static List<Game> Open { get { return all.FindAll(g => g.open()); } }
    }
}
