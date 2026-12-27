using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// Keepsakes (owner, 26 Dec 2026: "The Hearth plan", step 4; the list is in the review doc under "Keepsakes"): one thing from
    /// each hero's story, on the shelf of the Keepsakes page once you've watched the scene it comes from. Whether you have one
    /// is read from the scenes you've watched, so earlier progress counts. Three change after his final scene: Pizo and Xico take
    /// theirs back (the shelf keeps an empty place), and Ari ties one more knot in his.
    /// Pictures: Resources/Keepsakes/&lt;hero id&gt;.png when Muse has painted them, else a plain icon.
    /// </summary>
    public static class Keepsakes
    {
        public class Item
        {
            /// <summary>The hero's card id, the keepsake's name and the line on the shelf.</summary>
            public string hero, name, line;
            /// <summary>What it comes from: "ep1".."ep3" for a bond story, else a Hearth scene's id.</summary>
            public string after;
            /// <summary>The line once his final scene (id_final1 or 2) is watched, and whether he has it back then.</summary>
            public string finalLine; public bool returned;
        }

        static readonly List<Item> all = new List<Item>();
        static readonly Dictionary<string, Item> byHero = new Dictionary<string, Item>();

        static void Add(string hero, string after, string name, string line, string finalLine = null, bool returned = false)
        {
            var i = new Item { hero = hero, after = after, name = name, line = line, finalLine = finalLine, returned = returned };
            all.Add(i); byHero[hero] = i;
        }

        static Keepsakes()
        {
            // ---- things he gives you in his story ----
            Add("tezca", "ep3", "A small red feather", "His mother made it, so it's the best thing he's got. It means you're family.");
            Add("hector", "ep3", "The second gate pin", "There used to be only one. It opens the old gate, so you can always come home.");
            Add("reyn", "ep3", "A red-feathered arrow", "Every other arrow he makes is for something. This one's just for you.");
            Add("ollin", "ep3", "The first-rain jar", "Rain from the first storm of spring, to keep a house safe. Don't drink it. He means it.");
            Add("pip", "ep3", "The jade flower", "He looked all day for it. It's the luckiest one there is.");
            Add("kusi", "ep3", "A knotted cord", "It says, \"Meet me at the steps at noon. Bring food.\" The twist at the end is \"please\".");
            Add("elden", "canoe", "The canoe sketch", "The fields, the canoe, and you, paddling. Every expedition needs a painter.");
            Add("garrick", "ep3", "A small copper bell", "For your door curtain, so you'll hear when someone comes. Nobody ordered it.");
            Add("durgan", "room", "The ninth cup", "Seven mugs had names carved on them. This plain one was poured for you.");
            Add("kael", "ep1", "A practice blade", "He handed it over without a word. Then he told you not to be late.");
            Add("vesper", "ep2", "One dagger", "He slid it over handle first and said to hold it a while. He hasn't said how long a while is.");
            Add("ishan", "ep3", "The rolled map", "He says navigators lose their most precious maps, so you'd better keep this one.");
            Add("griff", "ep1", "One button", "Somebody paid him with it. He counted it out loud, then flipped it to you.");
            Add("hildergrant", "ep3", "The singed card", "He'd want it back if you won. You did. He hasn't asked.");
            Add("brannoc", "ep3", "A tiny gold figure", "It's you: no fur, no tail, and a very determined face. Don't tell the lake.");
            Add("toma", "ep3", "The staying lantern", "Keep it lit, and nobody can say they couldn't find you.");
            Add("kemmet", "room", "A white feather", "He has others. It's only a feather. People always think it's more.");
            Add("finn", "ep2", "A little snail shell", "A reef token. It means you're crew now. His crew.");
            Add("marrek", "ep3", "A perfect pearl", "Not for sale. It never was.");
            Add("ozric", "ep3", "A lopsided charm", "A good curse. Anyone who means you harm will trip on every stair for a year.");
            Add("jasper", "room", "The third message", "For a bad day, he said. You haven't opened it yet.");
            Add("nilo", "room", "A sketch of you laughing", "He says it's his best one. He wanted it to be with someone who'd keep it.");
            Add("cuica", "room", "An ember feather", "The tip still glows. It goes to a dancer's first true audience: the one who stayed.");
            Add("lin", "lin_dawn", "A stick", "Feet first, then knees, then everything else, when it's ready.");
            Add("ari", "room", "The river-seed string", "Twenty knots, one for each of his crew. You're minding it till the race.", "Twenty-one knots. That's the crew. Everybody's here.");
            Add("pizo", "room", "The carved fish", "It was his grandfather's. Keep it until he's ready for the deep water.", "It's back with him, out where it's deep. You kept it as long as he needed.", true);
            Add("xico", "room", "An obsidian chip", "The first piece he ever knapped. It wouldn't cut maize. Don't lose it. He'll know.", "He wears it now, where the feathers meet. You didn't lose it.", true);
            // ---- things that grow out of a scene ----
            Add("bram", "ep3", "A Pit hand wrap", "Three summers undefeated, and he'd never had anyone in his corner. Now he has.");
            Add("rowan", "ep3", "Half a ribbon", "The other half is tied round a sapling, so the tree remembers who to wait for.");
            Add("renzo", "ep3", "A cord with 24 knots", "One knot for every bowl he served that night. The last one is you.");
            Add("corin", "ep3", "A strip of satchel leather", "One mark, and not for anything he mended. It's for the night someone sat with him.");
            Add("aurelian", "ep2", "A chocolate cup", "There's still a little sand in it. He asked you to be honest about the seawater.");
            Add("bartholomew", "room", "A frayed tent cord", "He re-tied your tent flap that same night. This is the old one. He did not argue about it. You did.");
            Add("caelum", "ep1", "A surprised mask", "He only buys the ones that look surprised. It's the one face he never learned to do.");
            Add("lucien", "room", "A carved wooden rose", "There's no oath with this one. He carved it standing up.");
            Add("noct", "room", "A torn strip of your requiem", "He tore it up because it wouldn't end. These are the last three notes. They go up, like a question.");
            Add("thane", "thane_grove", "A bark tag", "Its twin is on the tree you planted together. Come back in ten years, and there'll be shade.");
            Add("lumen", "ep3", "A four-line song", "Painted in small dots. You still get the end wrong. He still hasn't told you.");
            Add("kesh", "room", "One loose dart", "He took the pouch back in the morning and left this. He says he miscounted. He never miscounts.");
            Add("tavi", "room", "The potter's message", "He dropped it the day the beasts came, and found it weeks later. It's something about a lid.");
            Add("breno", "ep3", "One cacao bean", "The fifteenth he ever earned. There are witnesses. Some witnesses.");
            Add("lanu", "room", "A moonflower", "The first bloom from your seedling. It hasn't gone soft. His flowers don't.");
            Add("tzayul", "fav_tzayul", "An old draft", "Every word of his proclamation has changed since, except two. They're both you.");
        }

        public static List<Item> All { get { return all; } }

        /// <summary>His keepsake (forms share their card's), or null.</summary>
        public static Item Of(CharacterData c) { Item i; return c != null && byHero.TryGetValue(Game.Card(c.id), out i) ? i : null; }

        /// <summary>You've watched the scene it comes from. (TEST MODE (remove before release): every one is on the shelf.)</summary>
        public static bool Has(CharacterData c)
        {
            var i = Of(c);
            return i != null && Game.Owned(c.id) != null && (TestMode.On || Earned(c, i));
        }

        static bool Earned(CharacterData c, Item i)
        {
            if (i.after.Length == 3 && i.after.StartsWith("ep", System.StringComparison.Ordinal))
                return Game.Save.readStories.Contains(Game.EpisodeKey(c, i.after[2] - '1'));
            return LodgeCityScreen.SceneSeen(c.id, i.after);
        }

        static bool FinalSeen(CharacterData c, Item i)
        {
            return i.finalLine != null && (LodgeCityScreen.SceneSeen(c.id, i.hero + "_final1") || LodgeCityScreen.SceneSeen(c.id, i.hero + "_final2"));
        }

        /// <summary>The line on the shelf now.</summary>
        public static string Line(CharacterData c) { var i = Of(c); return i == null ? "" : FinalSeen(c, i) ? i.finalLine : i.line; }

        /// <summary>He has it back: the shelf shows its empty place.</summary>
        public static bool Returned(CharacterData c) { var i = Of(c); return i != null && i.returned && FinalSeen(c, i); }

        /// <summary>Call when one of his scenes ends: tells you, once, that he gave you his keepsake.</summary>
        public static void Tell(CharacterData c)
        {
            if (!Untold(c) || TestMode.On) return;
            Game.Save.keepsakesTold.Add(Game.Card(c.id));
            Game.Commit();
            if (GameRoot.I != null) GameRoot.I.Toast(c.ShortName + " gave you a keepsake.");
        }

        static bool Untold(CharacterData c)
        {
            if (Game.Save.keepsakesTold == null) Game.Save.keepsakesTold = new List<string>();
            return Has(c) && !Game.Save.keepsakesTold.Contains(Game.Card(c.id));
        }

        /// <summary>The page was opened: whatever is on it doesn't need telling again.</summary>
        public static void Seen()
        {
            if (TestMode.On) return;
            bool any = false;
            foreach (var c in Game.OwnedCharacters()) if (Untold(c)) { Game.Save.keepsakesTold.Add(Game.Card(c.id)); any = true; }
            if (any) Game.Commit();
        }
    }
}
