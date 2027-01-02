using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Your birthday party in Your Room (Kyle, 1 Jan 2027; mocked up first): up to six guests, each with his approved birthday line, a wish in
    /// copal smoke, and one reed a year for your year bundle (the Aztecs counted years in reeds and tied 52 of them together). It lasts the
    /// whole birthday; a birthday you missed waits a week, until you have made the wish. YourRoomScreen draws it.
    /// </summary>
    public static class RoomParty
    {
        public const int Seats = 6, WaitDays = 7;

        /// <summary>The beta's own tool: a party now, whatever the day; nothing of it is saved.</summary>
        [AutoStaticsCleanup] public static bool Test;
        [AutoStaticsCleanup] static bool testWished;

        /// <summary>The year of the birthday whose party is on, or 0.</summary>
        public static int YearOn(SaveData s, DateTime now)
        {
            DateTime on;
            for (int y = now.Year; y >= now.Year - 1; y--)
            {
                if (!Birthdays.Yours(s, y, out on)) return 0;
                int days = (int)(now.Date - on.Date).TotalDays;
                if (days < 0 || days > WaitDays) continue;
                if (days == 0 || !Reeds(s).Contains(y) || s.partyDay == now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) return y;
            }
            return 0;
        }

        public static bool On { get { return Game.Save != null && HearthCity.On && (Test || YearOn(Game.Save, Game.Clock) != 0); } }

        static List<int> Reeds(SaveData s) { return s.yearReeds ?? (s.yearReeds = new List<int>()); }

        /// <summary>How many reeds are in the bundle.</summary>
        public static int Count { get { return Reeds(Game.Save).Count + (Test && testWished ? 1 : 0); } }

        /// <summary>This party's wish has been made.</summary>
        public static bool Wished { get { return Test ? testWished : Reeds(Game.Save).Contains(YearOn(Game.Save, Game.Clock)); } }

        /// <summary>Makes the wish: one reed a year, never two for the same one.</summary>
        public static void Wish()
        {
            if (Wished) return;
            if (Test) { testWished = true; return; }
            int y = YearOn(Game.Save, Game.Clock);
            if (y == 0) return;
            Reeds(Game.Save).Add(y); Game.Save.partyDay = Game.Today;
            Game.Commit();
        }

        public static void TestParty(bool on) { Test = on; testWished = false; }

        // ---------- who comes ----------

        /// <summary>The three closest, the favourites (the one who greets you first, then your profile's), whoever fought beside you most,
        /// then the next closest until the table is full. Younger heroes are welcome.</summary>
        public static List<CharacterData> Invite(List<CharacterData> owned, SaveData s)
        {
            var close = owned.FindAll(c => Game.Owned(c.id) != null);
            close.Sort((a, b) =>
            {
                var x = Game.Owned(a.id); var y = Game.Owned(b.id);
                int d = y.bond.CompareTo(x.bond); if (d == 0) d = y.bondPoints.CompareTo(x.bondPoints);
                return d != 0 ? d : string.CompareOrdinal(a.id, b.id);
            });
            var l = new List<CharacterData>();
            Action<CharacterData> add = c => { if (c != null && l.Count < Seats && !l.Exists(o => Game.Card(o.id) == Game.Card(c.id))) l.Add(c); };
            for (int i = 0; i < 3 && i < close.Count; i++) add(close[i]);
            add(close.Find(HearthDay.Pinned));
            if (s.favorites != null) foreach (var id in s.favorites) if (!string.IsNullOrEmpty(id)) add(close.Find(c => Game.Card(c.id) == Game.Card(id)));
            CharacterData most = null; int fights = 0;
            foreach (var c in close) { int n = Game.Owned(c.id).fights; if (n > fights && !l.Contains(c)) { fights = n; most = c; } }
            if (l.Count < Seats) add(most);
            foreach (var c in close) add(c);
            return l;
        }

        /// <summary>Today's guests. The list is made once a day; somebody with a favour to ask comes when you've helped him.</summary>
        public static List<CharacterData> Guests()
        {
            var s = Game.Save; var owned = Game.OwnedCharacters();
            if (Test) return Invite(owned, s);
            if (s.partyListDay != Game.Today || s.partyGuests == null)
            {
                s.partyListDay = Game.Today;
                s.partyGuests = Invite(owned, s).ConvertAll(c => Game.Card(c.id));
                Game.Commit();
            }
            var l = new List<CharacterData>();
            foreach (var id in s.partyGuests)
            {
                var c = owned.Find(x => Game.Card(x.id) == id);
                if (c != null && !Favours.Here().Exists(f => f.hero == id && !Favours.Done(f))) l.Add(c);
            }
            return l;
        }

        /// <summary>His birthday line for you.</summary>
        public static string Line(CharacterData c)
        {
            var o = BirthdayLetters.Get(c.FormGroup);
            return o != null && !string.IsNullOrEmpty(o.yoursSay) ? o.yoursSay : Game.DB.Greeting(c, HearthCity.Hour);
        }

        // ---------- the bundle's words ----------

        static readonly string[] nth = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth" };
        static readonly string[] many = { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten" };

        public static string Which(int n)
        {
            n = Mathf.Max(1, n);
            string w = n <= 10 ? nth[n - 1] : n + (n % 100 >= 11 && n % 100 <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");
            return "Your " + w + " birthday here";
        }

        public static string About(int n)
        {
            return n <= 1 ? "A reed for the year, painted by everyone here and tied with red cord. Next year there will be two."
                : (n <= 10 ? many[n - 1] : n.ToString()) + " reeds now, one for each year. Ollin has started leaving room for more.";
        }
    }
}
