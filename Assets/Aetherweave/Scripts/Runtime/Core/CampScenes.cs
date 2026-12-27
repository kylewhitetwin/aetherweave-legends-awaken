using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// Where a hero's scenes play in Act 2 (the scene sort, "The Hearth plan" step 8; owner, 26 Dec 2026). Three kinds:
    ///  - Always at the camp: Durgan's and Bartholomew's. They can only be befriended in Act 2, so their scenes are written for the camp
    ///    and have no city version (Always).
    ///  - Moved to the camp in Act 2: scenes under the stars and in the bath whose text needs nothing of the city, once a word or two
    ///    of where you're sitting is changed (Words). In Act 1 they play in the city as written.
    ///  - Everything else is the city's, and plays as a flashback in Act 2.
    /// </summary>
    public static class CampScenes
    {
        class Spot { public string place, name; public Spot(string p, string n) { place = p; name = n; } }

        static readonly Dictionary<string, Spot> spots = new Dictionary<string, Spot>
        {
            { "tavern", new Spot("The Camp Kitchen", "Supper at the camp kitchen") },
            { "canoe", new Spot("The River", "Out on the river") },
            { "ball", new Spot("The Ruined Ball Court", "A game at the ruined court") },
            { "stars", new Spot("The Lookout Rock", "Stargazing from the lookout rock") },
            { "bath", new Spot("The Hot Springs", "The hot springs") },
            { "room", new Spot("Your Tent", "Your tent") },
            { "bart_workshop", new Spot("The Forge Corner", "Mending with Bartholomew") },
            { "durgan_yard", new Spot("The Olmec Ruins", "Stones with Durgan") },
            { "durgan_final1", new Spot("The Camp Kitchen", "The mead") },
            { "durgan_final2", new Spot("The Camp Kitchen", "The mead") },
        };

        static readonly HashSet<string> always = new HashSet<string> { "durgan", "bartholomew" };

        static readonly string[] Same = new string[0];

        /// <summary>The scenes that move to the camp, "hero/outing", and what changes in them there: old words, new words, in pairs.</summary>
        static readonly Dictionary<string, string[]> words = new Dictionary<string, string[]>
        {
            // under the stars, on the lookout rock
            { "noct/stars", Same },
            { "corin/stars", Same },
            { "reyn/stars", Same },
            { "lumen/stars", new[] { "on the lookout floor", "on the lookout rock" } },
            { "kemmet/stars", new[] { "Kemmet lies on the roof", "Kemmet lies on the lookout rock" } },
            { "kesh/stars", new[] { "Kesh lies on the rooftop", "Kesh lies on the lookout rock" } },
            { "nilo/stars", new[] { "on his back on the roof", "on his back on the lookout rock" } },
            { "ari/stars", new[] { "Ari lies on the gatehouse roof", "Ari lies on the lookout rock" } },
            { "cuica/stars", new[] { "Cuica lies on the gatehouse roof", "Cuica lies on the lookout rock" } },
            { "xico/stars", new[] { "Xico lies on the gatehouse roof", "Xico lies on the lookout rock" } },
            { "tavi/stars", new[] { "Tavi lies on the roof beside you", "Tavi lies on the lookout rock beside you", "A shooting star crosses the lake.", "A shooting star crosses the sky." } },
            { "pizo/stars", new[] { "Pizo lies on the roof", "Pizo lies on the lookout rock", "The lake smells different at night.", "The river smells different at night." } },
            { "brannoc/stars", new[] { "with his back against the parapet", "with his back against the rock" } },
            { "griff/stars", new[] { "to the lookout and sits on the parapet with", "to the lookout rock and sits on the edge with" } },
            { "lanu/stars", new[] { "hangs by his tail from the lookout's parapet", "hangs by his tail from the tree above the lookout rock" } },
            { "hildergrant/stars", new[] { "arrives at the lookout with", "arrives at the lookout rock with", "leans on the parapet beside you, looking out at the lake", "sits down on the rock beside you, looking out at the dark" } },
            { "thane/stars", new[] { "with his back against the lookout wall", "with his back against the lookout rock", "the wind across the lake", "the wind in the trees" } },
            { "toma/stars", new[] { "sets a lantern on the parapet", "sets a lantern on the rock", "The lake below holds every star twice.", "The river below holds every star twice." } },
            { "vesper/stars", new[] { "is already on the lookout when", "is already on the lookout rock when", "sitting on the parapet with", "sitting on the edge with", "Below, the city is dark except for the torches.", "Below, the camp is dark except for the fire." } },
            // in the hot springs
            { "kemmet/bath", Same }, { "kesh/bath", Same }, { "kusi/bath", Same }, { "lanu/bath", Same }, { "lin/bath", Same }, { "lucien/bath", Same },
            { "jasper/bath", Same }, { "thane/bath", Same }, { "xico/bath", Same }, { "brannoc/bath", Same }, { "renzo/bath", Same }, { "corin/bath", Same },
            { "cuica/bath", new[] { "arrives at the bathhouse with", "arrives at the hot springs with" } },
            { "reyn/bath", new[] { "Wake me if the bathhouse is attacked by raiders.", "Wake me if we're attacked by raiders." } },
            { "ari/bath", new[] { "the wettest otter in this city", "the wettest otter in this camp" } },
            { "griff/bath", new[] { "left in a heap by the curtain", "left in a heap on the bank", "The steam curls round the torches.", "The steam curls round the rocks." } },
            { "kael/bath", new[] { "Somewhere outside, the canal laps at the quay.", "Somewhere below, the river goes by.", "Don't tell Bram about the bathhouse.", "Don't tell Bram about this place." } },
            // in your tent
            { "noct/room", new[] { "sits down on the floor with his back to the wall", "sits down on the ground with his back to the tent pole" } },
        };

        /// <summary>Written only for the camp. (Before Act 2 it's shut, and listed by its city place, so the list gives nothing away.)</summary>
        public static bool Always(string hero, string outing) { return always.Contains(hero) && spots.ContainsKey(outing); }

        /// <summary>Where a scene plays at the camp and the name it's listed under. False when it's the city's.</summary>
        public static bool Of(string hero, string outing, out string place, out string name)
        {
            place = name = null;
            Spot s;
            if (!Always(hero, outing) && !words.ContainsKey(hero + "/" + outing)) return false;
            if (!spots.TryGetValue(outing, out s)) return false;
            place = s.place; name = s.name;
            return true;
        }

        /// <summary>A line as it's said at the camp.</summary>
        public static string Line(string hero, string outing, string text)
        {
            string[] w;
            if (text == null || !words.TryGetValue(hero + "/" + outing, out w)) return text;
            for (int i = 0; i + 1 < w.Length; i += 2) text = text.Replace(w[i], w[i + 1]);
            return text;
        }

        /// <summary>The moved scenes and their changes (the tests).</summary>
        public static Dictionary<string, string[]> Moved { get { return words; } }
    }
}
