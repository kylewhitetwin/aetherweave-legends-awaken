using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// Who is by the fire today (owner, 26 Dec 2026: "The Hearth plan", step 3). Three heroes: the pinned favourite, then heroes
    /// with news (the most important first), then others drawn fresh each day. The rest are in the roster drawer.
    ///
    /// News is a scene that opened since your last visit; without that rule nearly every hero would have news from the start.
    /// It stays until you watch the scene or look through his places, and then the next hero moves up. Your first visit ever only
    /// takes note of what is open. A hero who is asking one of today's favours has news too, until it's done, and a pair scene is news
    /// for both of its heroes.
    /// </summary>
    public static class HearthDay
    {
        /// <summary>What a hero has that's new, least important first.</summary>
        public enum News { None, Banter, Favour, Scene, Final }

        public const int Spots = 3;

        /// <summary>The word on his card and nameplate.</summary>
        public static string Label(News n) { return n == News.None ? "" : n == News.Final ? "Scene" : n == News.Favour ? "Needs you" : n.ToString(); }

        /// <summary>A steady number for today: the same all day, different tomorrow.</summary>
        public static int Roll(string what)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in Game.Today + "|" + what) { h ^= ch; h *= 16777619; }
                h ^= h >> 15; h *= 2246822519; h ^= h >> 13;
                return (int)(h & 0x7fffffff);
            }
        }

        // ---------- news ----------

        static string Key(CharacterData c, string outing) { return Game.Card(c.id) + ":" + outing; }

        /// <summary>The scenes he could play now that you haven't watched.</summary>
        static List<string> Unwatched(CharacterData c)
        {
            var l = new List<string>();
            foreach (var o in LodgeCityScreen.InviteOptions(c.id, false)) if (string.IsNullOrEmpty(o.why) && !o.seen) l.Add(o.outing);
            foreach (var o in LodgeCityScreen.PairOptions(c.id, false)) if (string.IsNullOrEmpty(o.why) && !o.seen) l.Add(o.outing);
            return l;
        }

        /// <summary>A visit: scenes that opened since the last one become news, and news that's been watched (or shut again) goes.</summary>
        public static void Visit()
        {
            var s = Game.Save;
            if (s == null || TestMode.On) return;   // test mode opens every scene: it must not mark them all as known
            if (s.hearthKnown == null) s.hearthKnown = new List<string>();
            if (s.hearthNews == null) s.hearthNews = new List<string>();
            bool changed = false;
            var known = new HashSet<string>(s.hearthKnown);
            var open = new HashSet<string>();
            foreach (var c in Game.OwnedCharacters())
                foreach (var id in Unwatched(c))
                {
                    var k = Key(c, id);
                    open.Add(k);
                    if (!known.Add(k)) continue;
                    s.hearthKnown.Add(k); changed = true;
                    if (s.hearthVisited) s.hearthNews.Add(k);
                }
            if (s.hearthNews.RemoveAll(k => !open.Contains(k)) > 0) changed = true;
            if (!s.hearthVisited) { s.hearthVisited = true; changed = true; }
            if (changed) Game.Commit();
        }

        /// <summary>You looked through his places: his scenes aren't news any more.</summary>
        public static void Looked(CharacterData c)
        {
            if (c == null || Game.Save.hearthNews == null) return;
            var own = Game.Card(c.id) + ":";
            if (Game.Save.hearthNews.RemoveAll(k => k.StartsWith(own, System.StringComparison.Ordinal)) > 0) Game.Commit();
        }

        public static News For(CharacterData c)
        {
            if (c == null) return News.None;
            // TEST MODE (remove before release): every scene is open, so about one hero in six has news, to see how it looks
            if (TestMode.On) return Roll("test:" + Game.Card(c.id)) % 6 == 0 && Unwatched(c).Count > 0 ? News.Scene : News.None;
            var best = Favours.AskedBy(c) ? News.Favour : News.None;
            var own = Game.Card(c.id) + ":";
            if (Game.Save.hearthNews != null)
                foreach (var k in Game.Save.hearthNews)
                    if (k.StartsWith(own, System.StringComparison.Ordinal)) { if (k.Contains("_final")) return News.Final; best = News.Scene; }
            return best;
        }

        /// <summary>He has a new scene and you can watch it today: pair scenes always, his own ones until the day's scene is used.</summary>
        public static bool SceneNow(CharacterData c)
        {
            var n = For(c);
            if (n != News.Scene && n != News.Final) return false;
            if (!LodgeCityScreen.InviteSpentToday) return true;
            var own = Game.Card(c.id) + ":pair:";
            return Game.Save.hearthNews != null && Game.Save.hearthNews.Exists(k => k.StartsWith(own, System.StringComparison.Ordinal));
        }

        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static string calledFor;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static bool calls;

        /// <summary>The red dot on Heroes and on the Hearth's tab (Kyle, 1 Jan): a new scene you can watch today, somebody in your room
        /// you haven't been in to see, or a keepsake you haven't looked at. Only with the city map.</summary>
        public static bool Calls()
        {
            var s = Game.Save;
            if (s == null || !HearthCity.On || !Unlocks.Has(Feature.Interact)) return false;
            // worked out again only when something it depends on has changed
            int bonds = 0; foreach (var c in Game.OwnedCharacters()) { var o = Game.Owned(c.id); if (o != null) bonds += o.bond; }
            string key = Game.Today + "|" + s.cleared.Count + "|" + bonds + "|" + (s.seenScenes != null ? s.seenScenes.Count : 0) + "|" + (s.hearthNews != null ? s.hearthNews.Count : 0) + "|" + (s.hearthKnown != null ? s.hearthKnown.Count : 0)
                + "|" + s.readStories.Count + "|" + (s.roomSeen != null ? s.roomSeen.Count : 0) + "|" + s.roomReady + "|" + s.roomMet + "|" + LodgeCityScreen.InviteSpentToday + YourRoom.TestVisit + RoomParty.Test + TestMode.On;
            if (key == calledFor) return calls;
            calledFor = key;
            return calls = (YourRoom.Visitor() != null && s.roomMet != Game.Today) || YourRoom.AnyNew || SceneWaits();
        }

        /// <summary>A scene that is news, or will be at your next visit, and can be watched today.</summary>
        static bool SceneWaits()
        {
            var s = Game.Save; var l = Game.OwnedCharacters();
            if (l.Exists(SceneNow)) return true;
            if (TestMode.On || !s.hearthVisited || s.hearthKnown == null) return false;
            bool spent = LodgeCityScreen.InviteSpentToday; var known = new HashSet<string>(s.hearthKnown);
            foreach (var c in l) foreach (var id in Unwatched(c)) if ((!spent || id.StartsWith("pair:", System.StringComparison.Ordinal)) && !known.Contains(Key(c, id))) return true;
            return false;
        }

        // ---------- the pinned favourite ----------

        public static bool Pinned(CharacterData c) { return c != null && !string.IsNullOrEmpty(Game.Save.hearthPin) && Game.Save.hearthPin == Game.Card(c.id); }

        /// <summary>Pins him by the fire (one at a time), or lets him go.</summary>
        public static void Pin(CharacterData c, bool on)
        {
            if (c == null) return;
            if (on) Game.Save.hearthPin = Game.Card(c.id);
            else if (Pinned(c)) Game.Save.hearthPin = "";
            Game.Commit();
        }

        // ---------- the fire ----------

        /// <summary>Today's heroes by the fire, most important first: the pinned one, then news, then the day's draw. The first
        /// stands in the middle, the second on the left, the third on the right.</summary>
        public static List<CharacterData> ByTheFire()
        {
            var news = new Dictionary<string, News>();
            var l = Game.OwnedCharacters();
            foreach (var c in l) news[c.id] = For(c);
            l.RemoveAll(c => Favours.AskedBy(c) && !Pinned(c));   // he's waiting with the others who need a favour
            l.RemoveAll(HearthCity.Away);   // the city map (beta): he's at his own place
            l.Sort((a, b) =>
            {
                bool pa = Pinned(a), pb = Pinned(b);
                if (pa != pb) return pa ? -1 : 1;
                int d = news[b.id].CompareTo(news[a.id]);
                if (d != 0) return d;
                d = Roll(a.id).CompareTo(Roll(b.id));
                return d != 0 ? d : string.CompareOrdinal(a.id, b.id);
            });
            if (l.Count > Spots) l.RemoveRange(Spots, l.Count - Spots);
            return l;
        }

        /// <summary>The two in the pair view today: a pair with written banter, one with a scene to watch first; else two others
        /// from the day's draw. Never somebody by the fire or asking a favour. Null when fewer than two are left.</summary>
        public static List<CharacterData> PairHere(List<CharacterData> fire)
        {
            var free = Game.OwnedCharacters().FindAll(c => !fire.Contains(c) && !Favours.AskedBy(c) && !HearthCity.Away(c));
            List<CharacterData> best = null; int score = -1;
            foreach (var w in LodgeCityScreen.WrittenPairs())
            {
                var a = free.Find(c => Game.Card(c.id) == w[0]); var b = free.Find(c => Game.Card(c.id) == w[1]);
                if (a == null || b == null || LodgeCityScreen.PairBanter(a, b, 0) == null) continue;
                int s = Roll("pair:" + w[0] + "+" + w[1]) % 1000 + (PairNews(a, b) ? 1000 : 0);
                if (s > score) { score = s; best = new List<CharacterData> { a, b }; }
            }
            if (best != null) return best;
            if (free.Count < 2) return null;
            free.Sort((x, y) => { int d = Roll("pair:" + x.id).CompareTo(Roll("pair:" + y.id)); return d != 0 ? d : string.CompareOrdinal(x.id, y.id); });
            return free.GetRange(0, 2);
        }

        /// <summary>These two have a scene open together that you haven't watched.</summary>
        public static bool PairNews(CharacterData a, CharacterData b)
        {
            return LodgeCityScreen.PairOptions(a.id, false).Exists(o => o.partner == b.id && string.IsNullOrEmpty(o.why) && !o.seen);
        }

        /// <summary>The roster drawer's order: news first, then the closest bond.</summary>
        public static List<CharacterData> Roster()
        {
            var news = new Dictionary<string, News>();
            var l = Game.OwnedCharacters();
            foreach (var c in l) news[c.id] = For(c);
            l.Sort((a, b) =>
            {
                int d = news[b.id].CompareTo(news[a.id]);
                if (d == 0) d = Game.Owned(b.id).bond.CompareTo(Game.Owned(a.id).bond);
                if (d == 0) d = string.CompareOrdinal(a.ShortName, b.ShortName);
                return d != 0 ? d : string.CompareOrdinal(a.id, b.id);
            });
            return l;
        }

        /// <summary>One thing said by the fire.</summary>
        public class Said { public CharacterData who; public string line; }

        /// <summary>The day's banter: a pair by the fire who have written banter use it (LodgeCityScreen.PairBanter);
        /// otherwise two of the three each say one of their own lines. Empty with fewer than two heroes.</summary>
        public static List<Said> Banter(List<CharacterData> fire)
        {
            // a pair with written banter uses it (step 6)
            for (int i = 0; i < fire.Count; i++)
                for (int j = i + 1; j < fire.Count; j++)
                {
                    var written = LodgeCityScreen.PairBanter(fire[i], fire[j], Roll("banter"));
                    if (written != null) return written;
                }
            var l = new List<Said>();
            var talkers = fire.FindAll(c => c.tapLines != null && c.tapLines.Count > 0);
            if (talkers.Count < 2) return l;
            if (talkers.Count > 2) talkers.RemoveAt(Roll("quiet") % talkers.Count);
            foreach (var c in talkers) l.Add(new Said { who = c, line = c.tapLines[Roll("line:" + c.id) % c.tapLines.Count] });
            return l;
        }
    }
}
