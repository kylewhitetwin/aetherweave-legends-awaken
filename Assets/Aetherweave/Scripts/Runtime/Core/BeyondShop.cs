using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// "Bound from Beyond" (owner-approved 26 Dec; replaces the planned banner): a reward shop paid with Beyond Threads, a
    /// currency only the campaign gives (never sold). The first clear of each Act 1 chapter's last stage (chapters I to XI)
    /// pays 12 Threads, once per chapter (SaveData.beyondPaid); saves that had finished chapters before this update are
    /// paid once on load (BackPay, flag SaveData.beyondBackPay). The shop, a tab in the Shop (ShopSection.Beyond), sells
    /// Corin, Sir Lucien and Lumen and their signature weapons, 22 Threads each, each once (SaveData.beyondBought).
    /// Buying a hero plays his arrival scene (stories arrival_corin, arrival_lucien, arrival_lumen); a hero the player
    /// owns from any source can replay his. The tab's origins map lights a pin per owned hero; all three give the
    /// profile title "Bound from Beyond" once (SaveData.beyondTitle).
    /// </summary>
    public static class BeyondShop
    {
        public const string Name = "Bound from Beyond";
        public const string Title = "Bound from Beyond";
        /// <summary>Threads for finishing a chapter, and the price of every item.</summary>
        public const int ChapterReward = 12, Price = 22;
        /// <summary>Act 1's chapters (I to XI, indices 0 to 10) pay; later chapters don't.</summary>
        public const int Chapters = 11;

        public class Item
        {
            public string id;        // a hero id or a weapon id
            public bool hero;
            public string owner;     // the hero (for a weapon, whose signature it is)
            public string place;     // the origins map pin (heroes only)
            public float x, y;       // the pin on the map (0-1), just under his home's little picture
            public float bend;       // how far his thread bows up (or down) on its way from the Sunwheel
            public bool beside;      // his name stands right of the pin, not under it
        }

        public static readonly Item[] Items =
        {
            new Item { id = "corin", hero = true, owner = "corin", place = "Imperial palace, China", x = 0.757f, y = 0.565f, bend = -0.10f },
            new Item { id = "lucien", hero = true, owner = "lucien", place = "England", x = 0.4457f, y = 0.728f, bend = 0.16f },
            new Item { id = "lumen", hero = true, owner = "lumen", place = "Madagascar", x = 0.603f, y = 0.13f, bend = -0.14f, beside = true },
            new Item { id = "sig_corin", owner = "corin" },
            new Item { id = "sig_lucien", owner = "lucien" },
            new Item { id = "sig_lumen", owner = "lumen" },
        };

        /// <summary>The Sunwheel on the map, where every thread starts.</summary>
        public const float SunX = 0.165f, SunY = 0.571f;

        public static Item Find(string id)
        {
            foreach (var i in Items) if (i.id == id) return i;
            return null;
        }

        /// <summary>The arrival scene's story id for a hero.</summary>
        public static string ArrivalId(string heroId) { return "arrival_" + heroId; }
        public static StoryScene Arrival(string heroId) { return Game.DB != null ? Game.DB.Story(ArrivalId(heroId)) : null; }

        static SaveData S { get { return Game.Save; } }

        public static int Threads { get { return S != null ? S.beyondThreads : 0; } }

        // ---------- earning ----------

        /// <summary>The last stage of a campaign chapter (the content's order), or null.</summary>
        public static StageData LastStageOf(int chapter)
        {
            var db = Game.DB;
            if (db == null) return null;
            for (int i = db.stages.Count - 1; i >= 0; i--)
                if (db.stages[i] != null && db.stages[i].chapter == chapter) return db.stages[i];
            return null;
        }

        /// <summary>Whether a stage is the last of an Act 1 chapter (so its first clear pays).</summary>
        public static bool IsChapterEnd(StageData s)
        {
            return s != null && s.InCampaign && s.chapter < Chapters && LastStageOf(s.chapter) == s;
        }

        /// <summary>A chapter whose last stage is cleared and hasn't paid yet: pays its Threads. Returns what it paid (0 or 12).</summary>
        static int PayChapter(int chapter)
        {
            if (S == null || chapter < 0 || chapter >= Chapters) return 0;
            if (S.beyondPaid == null) S.beyondPaid = new List<int>();
            if (S.beyondPaid.Contains(chapter)) return 0;
            var last = LastStageOf(chapter);
            if (last == null || S.cleared == null || !S.cleared.Contains(last.id)) return 0;
            S.beyondPaid.Add(chapter);
            S.beyondThreads += ChapterReward;
            return ChapterReward;
        }

        /// <summary>Call after a campaign stage is cleared (and added to the cleared list): if it is a chapter's last stage
        /// and that chapter hasn't paid, pays 12 Threads. Clearing it again pays nothing. Doesn't commit.</summary>
        public static int OnStageCleared(StageData s)
        {
            return IsChapterEnd(s) ? PayChapter(s.chapter) : 0;
        }

        /// <summary>Once per save (on load): pays every Act 1 chapter finished before the Threads existed. Returns the Threads paid.</summary>
        public static int BackPay()
        {
            if (S == null || S.beyondBackPay) return 0;
            S.beyondBackPay = true;
            int paid = 0;
            for (int c = 0; c < Chapters; c++) paid += PayChapter(c);
            return paid;
        }

        // ---------- buying ----------

        public static bool Bought(string id) { return S != null && S.beyondBought != null && S.beyondBought.Contains(id); }

        public static bool CanAfford() { return Threads >= Price; }

        public static bool CanBuy(string id)
        {
            var it = Find(id);
            if (it == null || Bought(id) || !CanAfford() || Game.DB == null) return false;
            return it.hero ? Game.DB.Character(id) != null : Game.DB.Weapon(id) != null;
        }

        /// <summary>Buys an item: spends 22 Threads, gives the hero (a duplicate becomes Totems, as from a summon) or the
        /// weapon (a duplicate is another copy, as from the forge). Returns a short label, or null if it can't be bought.
        /// Doesn't commit.</summary>
        public static string Buy(string id)
        {
            if (!CanBuy(id)) return null;
            var it = Find(id);
            S.beyondThreads -= Price;
            if (S.beyondBought == null) S.beyondBought = new List<string>();
            S.beyondBought.Add(id);
            if (it.hero)
            {
                var c = Game.DB.Character(id);
                string label;
                if (Game.Owned(id) == null) { Game.AddHero(id); label = c.displayName + " has joined you"; }
                else label = c.displayName + " · Duplicate · " + Ascension.Duplicate(c);
                GrantTitle();
                return label;
            }
            var w = Game.DB.Weapon(id);
            Weapons.Grant(w);
            return w.displayName;
        }

        // ---------- the origins map and its title ----------

        /// <summary>A pin is lit when the player owns that hero (from this shop or a banner).</summary>
        public static bool Lit(Item pin) { return pin != null && Game.Owned(pin.id) != null; }

        public static bool AllLit()
        {
            foreach (var i in Items) if (i.hero && !Lit(i)) return false;
            return true;
        }

        /// <summary>All three pins lit: the title "Bound from Beyond", once. Returns true if it was just granted. Doesn't commit.</summary>
        public static bool GrantTitle()
        {
            if (S == null || S.beyondTitle || !AllLit()) return false;
            S.beyondTitle = true;
            return true;
        }
    }
}
