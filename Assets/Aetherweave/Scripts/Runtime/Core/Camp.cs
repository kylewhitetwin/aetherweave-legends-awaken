using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// The people of the Act 2 camp (owner, 26 Dec 2026: "The Hearth plan", step 7): the favours they ask, who stands by the fire
    /// with news, and the camp's own banter. (The camp doesn't grow: the owner retired the five stages the same day.)
    ///
    /// The words are story, so they aren't in this public repo: they are filled in by PxBook from
    /// Assets/Aetherweave/Private/Code/CampBook.cs, on the owner's PC. Without that file Act 2 has no favours (Ready is false).
    /// </summary>
    public static partial class Camp
    {
        /// <summary>One of the camp's people at the Hearth: a citizen (Citizens key), how he's called and his line.</summary>
        public class Exile { public string citizen, title, line; }

        public class Book
        {
            public List<Favours.Favour> favours = new List<Favours.Favour>();
            public List<Exile> exiles = new List<Exile>();
            /// <summary>Banter at the camp: Favours.PairKey to exchanges of { who speaks first (card id), his line, the other's answer }.</summary>
            public Dictionary<string, List<string[]>> banter = new Dictionary<string, List<string[]>>();
            /// <summary>Faces of people who ask favours: the name shown, to a citizen's key.</summary>
            public Dictionary<string, string> faces = new Dictionary<string, string>();
        }

        static partial void PxBook(Book b);

        static Book book;
        static Book B { get { if (book == null) { book = new Book(); PxBook(book); } return book; } }

        /// <summary>The camp's words are in this build.</summary>
        public static bool Ready { get { return B.favours.Count > 0; } }

        /// <summary>The camp is where the Hearth is now.</summary>
        public static bool Open { get { return Hearth.Act2 && Ready; } }

        public static List<Favours.Favour> AllFavours { get { return B.favours; } }

        /// <summary>The exile at the edge of the fire, a new one each day.</summary>
        public static bool ExileLine(int roll, out Citizens.Type who, out string title, out string line)
        {
            who = null; title = line = null;
            if (!Open || B.exiles.Count == 0) return false;
            var x = B.exiles[roll % B.exiles.Count];
            who = Citizens.Get(x.citizen); title = x.title; line = x.line;
            return who != null;
        }

        /// <summary>The portrait of someone who asks a favour at the camp, or null.</summary>
        public static UnityEngine.Sprite Face(string name)
        {
            var key = FaceKey(name);
            return key != null ? Citizens.Portrait(key) : null;
        }

        /// <summary>The same, by the name as StoryPlayer.NpcKey writes it.</summary>
        public static string LookKey(string npcKey) { foreach (var f in B.faces) if (StoryPlayer.NpcKey(f.Key) == npcKey) return f.Value; return null; }

        public static string FaceKey(string name) { string key; return !string.IsNullOrEmpty(name) && B.faces.TryGetValue(name, out key) ? key : null; }

        /// <summary>A pair's exchange at the camp, or null when none is written for them.</summary>
        public static string[] Banter(string cardA, string cardB, int roll)
        {
            List<string[]> l;
            return Open && B.banter.TryGetValue(Favours.PairKey(cardA, cardB), out l) && l.Count > 0 ? l[roll % l.Count] : null;
        }

        public static Dictionary<string, List<string[]>> AllBanter { get { return B.banter; } }
    }
}
