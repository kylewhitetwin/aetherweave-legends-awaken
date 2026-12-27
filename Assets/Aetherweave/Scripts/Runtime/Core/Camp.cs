using System;
using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// The camp of Act 2 (owner, 26 Dec 2026: "The Hearth plan", step 7): it grows through five stages, moved on by finished favours
    /// and, for the later ones, things from the farm. Each stage brings more people who ask favours, and adds something to the
    /// day's basket. The Hearth's painting stays the same, and places don't open with growth: they follow the story.
    ///
    /// The words (stages, favours, the exiles' lines, the camp's banter) are story, so they aren't in this public repo: they are filled
    /// in by PxBook from Assets/Aetherweave/Private/Code/CampBook.cs, on the owner's PC. Without that file there is no camp page and
    /// no favours in Act 2 (Ready is false).
    /// </summary>
    public static partial class Camp
    {
        public class Stage { public string name, text; }

        /// <summary>One of the camp's people at the Hearth: a citizen (Citizens key), how he's called, his line, and the first stage he's there.</summary>
        public class Exile { public string citizen, title, line; public int from = 1; }

        public class Book
        {
            public List<Stage> stages = new List<Stage>();
            public List<Favours.Favour> favours = new List<Favours.Favour>();
            public List<Exile> exiles = new List<Exile>();
            /// <summary>Banter at the camp: Favours.PairKey to exchanges of { who speaks first (card id), his line, the other's answer }.</summary>
            public Dictionary<string, List<string[]>> banter = new Dictionary<string, List<string[]>>();
            /// <summary>Faces of people who ask favours: the name shown, to a citizen's key.</summary>
            public Dictionary<string, string> faces = new Dictionary<string, string>();
        }

        /// <summary>What reaching a stage takes: favours done at the camp in all, crops from the farm (id, count) and cacao beans.</summary>
        public class Need { public int favours, beans; public string[] crops = new string[0]; public int[] counts = new int[0]; }

        public const int Stages = 5;

        static readonly Need[] needs =
        {
            new Need(),
            new Need { favours = 6, crops = new[] { "tule" }, counts = new[] { 15 } },
            new Need { favours = 15, crops = new[] { "maize", "squash" }, counts = new[] { 30, 12 } },
            new Need { favours = 27, crops = new[] { "chili" }, counts = new[] { 20 }, beans = 400 },
            new Need { favours = 42, crops = new[] { "amaranth", "marigold" }, counts = new[] { 12, 12 }, beans = 800 },
        };

        static partial void PxBook(Book b);

        static Book book;
        static Book B { get { if (book == null) { book = new Book(); PxBook(book); } return book; } }

        /// <summary>The camp's words are in this build.</summary>
        public static bool Ready { get { return B.stages.Count == Stages && B.favours.Count > 0; } }

        /// <summary>The camp is where the Hearth is now.</summary>
        public static bool Open { get { return Hearth.Act2 && Ready; } }

        public static List<Favours.Favour> AllFavours { get { return B.favours; } }

        // ---------- growing ----------

        const string TestStageKey = "aw.test.camp.stage";

        /// <summary>The stage it has reached, 1 to 5.</summary>
        public static int StageNow
        {
            get
            {
                int s = TestMode.On ? UnityEngine.PlayerPrefs.GetInt(TestStageKey, 1) : Game.Save.campStage;   // TEST MODE (remove before release): its own stage, so the save's isn't touched
                return s < 1 ? 1 : s > Stages ? Stages : s;
            }
        }

        /// <summary>TEST MODE (remove before release): shows the next stage, round to the first.</summary>
        public static void TestNext() { UnityEngine.PlayerPrefs.SetInt(TestStageKey, StageNow % Stages + 1); UnityEngine.PlayerPrefs.Save(); }

        public static Stage Info(int stage) { return stage >= 1 && stage <= B.stages.Count ? B.stages[stage - 1] : null; }

        /// <summary>What the next stage takes, or null at the last.</summary>
        public static Need Next { get { return StageNow < Stages ? needs[StageNow] : null; } }

        public static int FavoursDone { get { return Game.Save.campFavours; } }

        /// <summary>A favour finished at the camp.</summary>
        public static void Count() { if (!TestMode.On) Game.Save.campFavours++; }

        /// <summary>Everything the next stage takes is there.</summary>
        public static bool CanGrow
        {
            get
            {
                var n = Next;
                if (n == null || TestMode.On || FavoursDone < n.favours || Game.Save.gold < n.beans) return false;
                for (int i = 0; i < n.crops.Length; i++) if (Farm.Count(Farm.CropId(n.crops[i])) < n.counts[i]) return false;
                return true;
            }
        }

        /// <summary>Uses the things up and moves the camp on.</summary>
        public static bool Grow()
        {
            if (!Open || !CanGrow) return false;
            var n = Next;
            for (int i = 0; i < n.crops.Length; i++) Farm.Add(Farm.CropId(n.crops[i]), -n.counts[i]);
            Game.Save.gold -= n.beans;
            Game.Save.campStage = StageNow + 1;
            Game.Commit();
            return true;
        }

        // ---------- the day's basket ----------

        /// <summary>What the camp puts by for you each day at a stage: dishes (id), Honey Treats and beans.</summary>
        static void Basket(int stage, out List<string> dishes, out int treats, out int beans)
        {
            dishes = new List<string>(); treats = 0; beans = 0;
            if (stage >= 2) dishes.Add("atole");
            if (stage >= 3) dishes.Add("tamales");
            if (stage >= 4) treats = 1;
            if (stage >= 5) beans = 60;
        }

        /// <summary>A stage's basket in words ("1 Atole, 1 Tamales"), or "".</summary>
        public static string BasketText(int stage)
        {
            List<string> dishes; int treats, beans;
            Basket(stage, out dishes, out treats, out beans);
            var l = dishes.ConvertAll(d => "1 " + Farm.Dish(d).name);
            if (treats > 0) l.Add(treats + " Honey Treat");
            if (beans > 0) l.Add(beans + " cacao beans");
            return string.Join(", ", l.ToArray());
        }

        public static bool BasketWaiting { get { return Open && !TestMode.On && StageNow >= 2 && Game.Save.campBasketDay != Game.Today; } }

        /// <summary>Takes today's basket. Returns what was in it, or null.</summary>
        public static string TakeBasket()
        {
            if (!BasketWaiting) return null;
            List<string> dishes; int treats, beans;
            Basket(StageNow, out dishes, out treats, out beans);
            foreach (var d in dishes) Farm.Add(Farm.DishId(d), 1);
            Game.Save.treats += treats; Game.Save.gold += beans;
            Game.Save.campBasketDay = Game.Today;
            Game.Commit();
            return BasketText(StageNow);
        }

        // ---------- the people ----------

        /// <summary>The favours the camp's people ask at this stage (more as it grows).</summary>
        public static List<Favours.Favour> FavoursNow()
        {
            int s = StageNow;
            return B.favours.FindAll(f => f.from <= s);
        }

        /// <summary>The exile at the edge of the fire, a new one each day.</summary>
        public static bool ExileLine(int roll, out Citizens.Type who, out string title, out string line)
        {
            who = null; title = line = null;
            if (!Open) return false;
            int s = StageNow;
            var l = B.exiles.FindAll(e => e.from <= s);
            if (l.Count == 0) return false;
            var x = l[roll % l.Count];
            who = Citizens.Get(x.citizen); title = x.title; line = x.line;
            return who != null;
        }

        public static List<Exile> Exiles { get { return B.exiles; } }

        /// <summary>The portrait of someone who asks a favour at the camp, or null.</summary>
        public static UnityEngine.Sprite Face(string name)
        {
            string key;
            return !string.IsNullOrEmpty(name) && B.faces.TryGetValue(name, out key) ? Citizens.Portrait(key) : null;
        }

        public static string FaceKey(string name) { string key; return name != null && B.faces.TryGetValue(name, out key) ? key : null; }

        /// <summary>A pair's exchange at the camp, or null when none is written for them.</summary>
        public static string[] Banter(string cardA, string cardB, int roll)
        {
            List<string[]> l;
            return Open && B.banter.TryGetValue(Favours.PairKey(cardA, cardB), out l) && l.Count > 0 ? l[roll % l.Count] : null;
        }

        public static Dictionary<string, List<string[]>> AllBanter { get { return B.banter; } }
    }
}
